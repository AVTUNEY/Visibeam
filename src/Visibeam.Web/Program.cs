using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Localization;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Visibeam.Domain.Branding;
using Visibeam.Storage;
using Visibeam.Web.Accounts;
using Visibeam.Web.Api;
using Visibeam.Web.Billing;
using Visibeam.Web.Brands;
using Visibeam.Web.Features.Attribution;
using Visibeam.Web.Features.Audiences;
using Visibeam.Web.Features.Auditing;
using Visibeam.Web.Features.Boards;
using Visibeam.Web.Features.Breakdown;
using Visibeam.Web.Features.Compare;
using Visibeam.Web.Features.Errors;
using Visibeam.Web.Features.Events;
using Visibeam.Web.Features.Export;
using Visibeam.Web.Features.Heatmaps;
using Visibeam.Web.Features.Journeys;
using Visibeam.Web.Features.Overview;
using Visibeam.Web.Features.Properties;
using Visibeam.Web.Features.Realtime;
using Visibeam.Web.Features.Replays;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Revenue;
using Visibeam.Web.Features.SavedReports;
using Visibeam.Web.Features.Schedules;
using Visibeam.Web.Features.Sessions;
using Visibeam.Web.Features.Shares;
using Visibeam.Web.Features.Shell;
using Visibeam.Web.Features.Signals;
using Visibeam.Web.Features.Sites;
using Visibeam.Web.Features.Visitors;
using Visibeam.Web.Features.Vitals;
using Visibeam.Web.Hosting;
using Visibeam.Web.Icons;
using Visibeam.Web.Protection;
using Visibeam.Web.Providers;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
services.AddSingleton(TimeProvider.System);
services.AddSingleton(builder.Configuration.GetSection(BrandingOptions.Section).Get<BrandingOptions>() ?? new());
services.AddSingleton(builder.Configuration.GetSection(CollectorAddress.Section).Get<CollectorAddress>() ?? new());
services.AddSingleton(builder.Configuration.GetSection(IconOptions.Section).Get<IconOptions>() ?? new());
services.AddSingleton<IconStore>();
services.AddSignals(builder.Configuration);
services.AddPlans(builder.Configuration);
services.AddBrands();
services.AddWebStorage(builder.Configuration.GetSection(DatabaseOptions.Section).Get<DatabaseOptions>() ?? new());
services.AddAccountPages();
services.AddRazorComponents().AddInteractiveServerComponents(static options =>
        options.JSInteropDefaultCallTimeout = options.DisconnectedCircuitRetentionPeriod + TimeSpan.FromMinutes(1))
    .AddHubOptions(static options => options.MaximumReceiveMessageSize = LimitedStateSerializer<object>.LargestMessage)
    .RegisterPersistentService<ShareVisit>(RenderMode.InteractiveServer);
services.AddSingleton(typeof(PersistentComponentStateSerializer<>), typeof(LimitedStateSerializer<>));
services.AddLocalization();
services.AddHttpContextAccessor();
services.AddCascadingAuthenticationState();
services.AddProtection(builder.Configuration);
services.AddSignIn(builder.Configuration);
services.AddApi(builder.Configuration);
services.AddSingleton<SignInAttempts>();
services.AddSingleton<KnownBrowser>();
services.AddSingleton<ShareProofs>();
services.AddScoped<AuthenticationStateProvider, SessionStateProvider>();
services.AddScoped<CurrentWorkspace>();
services.AddSingleton<ShareAttempts>().AddScoped<ShareVisit>().AddScoped<ShareableProperties>();
services.AddScoped<ViewerMoments>();
services.AddScoped<SiteContexts>();
services.AddScoped<WorkspaceShell>();
services.AddScoped<ReportRunner>();
services.AddScoped<ValueSuggestions>();
services.AddScoped<PropertySuggestions>();
services.AddScoped<OverviewLoader>();
services.AddScoped<BreakdownLoader>();
services.AddScoped<CompareLoader>();
services.AddScoped<ExportAccess>();
services.AddScoped<ExportTables>();
services.AddScoped<ExportRun>();
services.AddScoped<PropertyExport>();
services.AddScoped<RevenueExport>();
services.AddScoped<AudiencesLoader>();
services.AddScoped<SiteTrends>();
services.AddScoped<RealtimeLoader>();
services.AddScoped<SessionsLoader>();
services.AddScoped<SessionProfileLoader>();
services.AddScoped<PropertyLoader>();
services.AddScoped<EventsLoader>();
services.AddScoped<SavedReportLoader>();
services.AddScoped<JourneyLoader>();
services.AddScoped<RevenueLoader>();
services.AddScoped<AttributionLoader>();
services.AddScoped<ReplaysLoader>().AddScoped<ReplayLoader>().AddScoped<HeatmapsLoader>();
services.AddScoped<VitalsLoader>().AddScoped<ErrorsLoader>().AddScoped<IssueLoader>();
services.AddScoped<BoardPartLoader>().AddScoped<BoardReadings>().AddScoped<PartOptionsLoader>().AddScoped<BoardSuggestion>();
services.AddHealthChecks().AddCheck<DatabaseReadiness>("database");
services.Configure<RequestLocalizationOptions>(static options =>
{
    options.DefaultRequestCulture = new RequestCulture(Languages.All[0]);
    options.SupportedCultures = [.. Languages.All];
    options.SupportedUICultures = [.. Languages.All];
});
var telemetry = services.AddOpenTelemetry()
    .WithMetrics(static metrics => metrics.AddAspNetCoreInstrumentation())
    .WithTracing(static traces => traces.AddAspNetCoreInstrumentation(ShareGate.HideTokens).AddNpgsql());
if (!string.IsNullOrEmpty(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
{
    telemetry.UseOtlpExporter();
}

var app = builder.Build();
await app.PrepareDatabaseAsync();
app.UseTrustedProxies();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseSecurityHeaders();
app.UseShares();
app.UseRequestLocalization();
app.UseAuthentication();
app.UsePersonCulture();
app.UseApi();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = static _ => false });
app.MapHealthChecks("/health/ready");
app.MapAccountActions();
app.MapProvider();
app.MapApi();
app.MapExports();
app.MapAuditExports();
app.MapIcons();
app.MapRecordings();
app.MapShares();
app.MapSchedules();
app.MapBrands();
app.MapVisitorData();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode(static options => options.ContentSecurityFrameAncestorsPolicy = null);
await app.RunAsync();
