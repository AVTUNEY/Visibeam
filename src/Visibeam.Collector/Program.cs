using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Visibeam.Collector.Collecting;
using Visibeam.Collector.Health;
using Visibeam.Collector.Opening;
using Visibeam.Collector.Recording;
using Visibeam.Collector.Tracking;
using Visibeam.Domain.Branding;
using Visibeam.Ingestion;
using Visibeam.Ingestion.Queueing;
using Visibeam.Ingestion.Recording;
using Visibeam.Storage;

const string ReadyPath = "/health/ready";
const string LivePath = "/health/live";
const string DefaultCollectPath = "/api/collect";

var builder = WebApplication.CreateSlimBuilder(args);
var collection = builder.Configuration.GetSection(CollectionOptions.Section).Get<CollectionOptions>() ?? new();
var database = builder.Configuration.GetSection(DatabaseOptions.Section).Get<DatabaseOptions>() ?? new();
var recording = builder.Configuration.GetSection(RecordingOptions.Section).Get<RecordingOptions>() ?? new();

builder.Services.AddSingleton(recording);
builder.Services.AddIngestion(collection);
builder.Services.AddCollectorStorage(database);
builder.Services.AddSingleton<ClientRequest>();
builder.Services.AddSingleton<EventCollector>();
builder.Services.AddSingleton<OpeningRecorder>();
builder.Services.AddSingleton<RecorderInvitations>().AddSingleton<RecordingCollector>();
builder.Services.AddHealthChecks().AddCheck<CollectorReadiness>("spool");
builder.Services.AddCors(static options => options.AddDefaultPolicy(static policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().WithMethods(HttpMethods.Get, HttpMethods.Post).SetPreflightMaxAge(TimeSpan.FromDays(1))));
var telemetry = builder.Services.AddOpenTelemetry()
    .WithMetrics(static metrics => metrics.AddMeter(CollectorMetrics.MeterName).AddAspNetCoreInstrumentation())
    .WithTracing(static traces => traces.AddNpgsql());
if (!string.IsNullOrEmpty(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
{
    OpenTelemetry.OpenTelemetryBuilderOtlpExporterExtensions.UseOtlpExporter(telemetry);
}

var app = builder.Build();
app.UseCors();
var collectPath = app.Configuration["Collection:Path"] ?? DefaultCollectPath;
app.MapCollection(collectPath);
app.MapRecording(collectPath, recording);
app.MapLinksAndPixels();
app.MapTracker(app.Configuration.GetSection(BrandingOptions.Section).Get<BrandingOptions>() ?? new(), collectPath);
app.MapHealthChecks(LivePath, new HealthCheckOptions { Predicate = static _ => false });
app.MapHealthChecks(ReadyPath);
await app.RunAsync();
