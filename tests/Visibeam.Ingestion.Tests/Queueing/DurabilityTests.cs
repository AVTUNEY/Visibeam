using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Queueing;

namespace Visibeam.Ingestion.Tests.Queueing;

public sealed class DurabilityTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("spool").FullName;
    private readonly FakeEventStore _store = new();

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public async Task Enqueue_AnswersOnlyAfterTheEventIsStored()
    {
        await using var pipeline = new Pipeline(_store, _directory);
        var answer = pipeline.Intake.EnqueueAsync(NewEvent());
        Assert.False(answer.IsCompleted);

        await pipeline.StartAsync();

        Assert.Equal(WriteResult.Stored, await answer);
        Assert.Single(_store.Stored);
    }

    [Fact]
    public async Task Enqueue_RefusesWhenTheQueueIsFull()
    {
        await using var pipeline = new Pipeline(_store, _directory, capacity: 1);
        _ = pipeline.Intake.EnqueueAsync(NewEvent());

        Assert.Equal(WriteResult.QueueFull, await pipeline.Intake.EnqueueAsync(NewEvent()));
    }

    [Fact]
    public async Task Outage_SpoolsEventsAndReplaysThemInANewProcess()
    {
        _store.IsDown = true;
        var original = NewEvent() with { Name = "იყიდა \"A\"\n", DistinctId = "ada" };
        await using (var first = new Pipeline(_store, _directory))
        {
            await first.StartAsync();
            Assert.Equal(WriteResult.Spooled, await first.Intake.EnqueueAsync(original));
        }

        await using var second = new Pipeline(_store, _directory);
        await second.ReplayAsync();
        Assert.Empty(_store.Stored);

        _store.IsDown = false;
        await second.ReplayAsync();

        Assert.Equivalent(original, Assert.Single(_store.Stored), strict: true);
        Assert.Empty(second.Spool.PendingFiles());
    }

    [Fact]
    public async Task Outage_WithAFullSpool_IsNotAcknowledged()
    {
        _store.IsDown = true;
        await using var pipeline = new Pipeline(_store, _directory, maxSpoolBytes: 0);
        await pipeline.StartAsync();

        Assert.Equal(WriteResult.Unavailable, await pipeline.Intake.EnqueueAsync(NewEvent()));
    }

    [Fact]
    public async Task PoisonEvent_DoesNotTakeItsNeighboursDown()
    {
        var events = Enumerable.Range(0, 9).Select(_ => NewEvent()).ToArray();
        _store.Poison = events[4].Id;
        await using var pipeline = new Pipeline(_store, _directory);
        var answers = events.Select(pipeline.Intake.EnqueueAsync).ToArray();

        await pipeline.StartAsync();
        var results = await Task.WhenAll(answers);

        Assert.Equal(WriteResult.Refused, results[4]);
        Assert.Equal(8, results.Count(static result => result == WriteResult.Stored));
        Assert.Equal(8, _store.Stored.Count);
        Assert.Single(Directory.GetFiles(Path.Combine(_directory, "rejected")));
    }

    [Fact]
    public async Task Stop_DrainsTheQueue()
    {
        await using var pipeline = new Pipeline(_store, _directory);
        var answers = Enumerable.Range(0, 50).Select(_ => pipeline.Intake.EnqueueAsync(NewEvent())).ToArray();

        await pipeline.StartAsync();
        await pipeline.StopAsync();

        Assert.All(answers, static answer => Assert.True(answer.IsCompletedSuccessfully));
        Assert.Equal(50, _store.Stored.Count);
        Assert.Equal(WriteResult.QueueFull, await pipeline.Intake.EnqueueAsync(NewEvent()));
    }

    [Fact]
    public async Task ReplayedPoison_IsSetAsideAndNeverDeleted()
    {
        _store.IsDown = true;
        var poison = NewEvent();
        await using var pipeline = new Pipeline(_store, _directory);
        await pipeline.StartAsync();
        await pipeline.Intake.EnqueueAsync(poison);
        _store.IsDown = false;
        _store.Poison = poison.Id;

        await pipeline.ReplayAsync();

        Assert.Empty(pipeline.Spool.PendingFiles());
        Assert.Single(Directory.GetFiles(Path.Combine(_directory, "rejected")));
    }

    private static CollectedEvent NewEvent() => TestEvents.Accepted(new() { Url = "/", Id = Guid.NewGuid() });
}
