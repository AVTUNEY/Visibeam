using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Queueing;

namespace Visibeam.Ingestion.Tests.Queueing;

public sealed class ReportingTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("spool").FullName;
    private readonly FakeEventStore _store = new();

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public async Task Report_CountsTheLastMinuteAndEverythingSinceTheStart()
    {
        await using var pipeline = new Pipeline(_store, _directory);
        await pipeline.StartAsync();
        await pipeline.ReportAsync();
        await SendAsync(pipeline, 3);
        pipeline.Clock.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal((3, 3), Counts(await pipeline.ReportAsync()));

        await SendAsync(pipeline, 2);
        pipeline.Clock.Advance(TimeSpan.FromSeconds(40));

        Assert.Equal((2, 5), Counts(await pipeline.ReportAsync()));
        pipeline.Clock.Advance(TimeSpan.FromMinutes(2));
        await pipeline.ReportAsync();
        pipeline.Clock.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal((0, 5), Counts(await pipeline.ReportAsync()));
    }

    [Fact]
    public async Task Report_ShowsAnOutageAndItsReplay()
    {
        _store.IsDown = true;
        await using var pipeline = new Pipeline(_store, _directory);
        await pipeline.StartAsync();
        await SendAsync(pipeline, 2);

        var during = await pipeline.ReportAsync();
        Assert.Equal((0, 2, pipeline.Clock.GetUtcNow(), null), (during.Stored, during.Spooled, during.LastFailureAt, during.LastReplayAt));
        Assert.True(during is { SpoolFiles: > 0, SpoolBytes: > 0 });

        _store.IsDown = false;
        pipeline.Clock.Advance(TimeSpan.FromMinutes(5));
        await pipeline.ReplayAsync();
        var after = await pipeline.ReportAsync();

        Assert.Equal((0, 0L, 2, pipeline.Clock.GetUtcNow()), (after.SpoolFiles, after.SpoolBytes, after.LastReplayEvents, after.LastReplayAt));
    }

    [Fact]
    public async Task Report_KeepsItsIdentityAcrossARestart()
    {
        await using var first = new Pipeline(_store, _directory);
        await using var second = new Pipeline(_store, _directory);

        Assert.Equal((await first.ReportAsync()).Id, (await second.ReportAsync()).Id);
    }

    [Fact]
    public async Task Report_CountsEventsThatCouldNotBeStored()
    {
        var poison = NewEvent();
        _store.Poison = poison.Id;
        await using var pipeline = new Pipeline(_store, _directory);
        await pipeline.StartAsync();
        Assert.Equal(WriteResult.Refused, await pipeline.Intake.EnqueueAsync(poison));

        var report = await pipeline.ReportAsync();

        Assert.Equal((1, 1), (report.Unstorable, report.SetAsideFiles));
    }

    private static (long Recent, long Total) Counts(Reporting.CollectorReport report) => (report.StoredLastMinute, report.Stored);

    private static CollectedEvent NewEvent() => TestEvents.Accepted(new() { Url = "/", Id = Guid.NewGuid() });

    private static async Task SendAsync(Pipeline pipeline, int count)
    {
        for (var index = 0; index < count; index++)
        {
            await pipeline.Intake.EnqueueAsync(NewEvent());
        }
    }
}
