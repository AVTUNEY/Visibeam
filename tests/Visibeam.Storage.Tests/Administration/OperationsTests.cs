using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Accounts;
using Visibeam.Ingestion.Reporting;
using Visibeam.Storage.Administration;
using Visibeam.Storage.Events;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Administration;

public sealed class OperationsTests(TestDatabase database)
{
    private readonly FakeTimeProvider _clock = new(EventBuilder.Start);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private CollectorReportStore Reports => new(database.Collector, _clock);

    [Fact]
    public async Task Overview_ShowsCollectorsToAdministratorsOnly()
    {
        var administrator = await database.AddPersonAsync("Admin", InstallationRole.Administrator);
        var busy = Report(Guid.NewGuid(), 120) with { Stored = 500, QueueDepth = 7, SpoolFiles = 2, SpoolBytes = 2_048, LastFailureAt = EventBuilder.Start };
        await Reports.SaveAsync(busy, Token);
        await Reports.SaveAsync(Report(Guid.NewGuid(), 30), Token);
        _clock.Advance(TimeSpan.FromSeconds(70));
        await Reports.SaveAsync(busy with { ReportedAt = _clock.GetUtcNow(), StartedAt = _clock.GetUtcNow(), StoredLastMinute = 90, LastFailureAt = null }, Token);
        var service = new OperationsService(database.Web, _clock);

        Assert.Null(await service.ReadAsync(await database.AddPersonAsync(), Token));
        var overview = (await service.ReadAsync(administrator, Token))!;

        Assert.Equal(90, overview.StoredLastMinute);
        var collector = overview.Collectors.Single(item => item.Id == busy.Id);
        Assert.Equal((500, 7, 2, 2_048, EventBuilder.Start), (collector.Stored, collector.QueueDepth, collector.SpoolFiles, collector.SpoolBytes, collector.LastFailureAt!.Value));
        Assert.False(collector.IsSilent(overview.At));
        Assert.Single(overview.Collectors, item => item.IsSilent(overview.At));
        Assert.True(overview.DatabaseBytes > overview.EventBytes);
        Assert.Equal(new(2026, 4, 1), overview.NextMonth);

        _clock.Advance(TimeSpan.FromDays(8));
        await Reports.SaveAsync(Report(Guid.NewGuid(), 1) with { ReportedAt = _clock.GetUtcNow() }, Token);
        Assert.Single((await service.ReadAsync(administrator, Token))!.Collectors);
    }

    [Fact]
    public async Task NextMonth_IsPreparedAhead()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2025, 1, 25, 0, 0, 0, TimeSpan.Zero));

        await new PartitionPreparation(database.Collector, clock, NullLogger<PartitionPreparation>.Instance).RunAsync(Token);

        Assert.Equal(5L, await database.ScalarAsync<long>("select count(*) from pg_class where relkind = 'r' and relname like '%\\_2025\\_02'"));
    }

    private CollectorReport Report(Guid id, long recent) => new(id, $"host-{id:N}", _clock.GetUtcNow(), _clock.GetUtcNow(), recent) { QueueCapacity = 20_000 };
}
