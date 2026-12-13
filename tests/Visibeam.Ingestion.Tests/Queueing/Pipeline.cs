using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Queueing;
using Visibeam.Ingestion.Reporting;
using Visibeam.Ingestion.Sites;
using Visibeam.Ingestion.Spooling;

namespace Visibeam.Ingestion.Tests.Queueing;

internal sealed class Pipeline : IAsyncDisposable
{
    private readonly ServiceProvider _services;

    public Pipeline(FakeEventStore store, string directory, long maxSpoolBytes = long.MaxValue, int capacity = 100)
    {
        Directory = directory;
        var options = new CollectionOptions
        {
            Secret = new string('s', 32),
            SpoolDirectory = directory,
            MaxSpoolBytes = maxSpoolBytes,
            QueueCapacity = capacity,
            Writers = 1,
        };
        _services = new ServiceCollection()
            .AddLogging()
            .AddMetrics()
            .AddSingleton<TimeProvider>(Clock)
            .AddSingleton<IEventStore>(store)
            .AddSingleton<ISiteSource, NoSites>()
            .AddSingleton<ICollectorReportStore>(Reports)
            .AddIngestion(options)
            .BuildServiceProvider();
    }

    public FakeTimeProvider Clock { get; } = new(TestEvents.Now);

    public KeptReports Reports { get; } = new();

    public string Directory { get; }

    public EventIntake Intake => _services.GetRequiredService<EventIntake>();

    public EventSpool Spool => _services.GetRequiredService<EventSpool>();

    public Task StartAsync() => Writer.StartAsync(TestContext.Current.CancellationToken);

    public Task StopAsync() => Writer.StopAsync(TestContext.Current.CancellationToken);

    public Task ReplayAsync() =>
        _services.GetServices<IHostedService>().OfType<SpoolReplayService>().Single().ReplayAsync(TestContext.Current.CancellationToken);

    public async Task<CollectorReport> ReportAsync()
    {
        await _services.GetServices<IHostedService>().OfType<CollectorReporter>().Single().ReportAsync(TestContext.Current.CancellationToken);
        return Reports.Reports[^1];
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    private EventWriterService Writer => _services.GetServices<IHostedService>().OfType<EventWriterService>().Single();
}
