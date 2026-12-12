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

    [Fact]
    public async Task ReplayedPoison_StaysPendingWhileItCannotBeSetAside()
    {
        await using var pipeline = new Pipeline(_store, _directory);
        var poison = await SpoolPoisonAsync(pipeline);
        var rejected = Path.Combine(_directory, "rejected");
        await File.WriteAllTextAsync(rejected, "", TestContext.Current.CancellationToken);

        await pipeline.ReplayAsync();
        Assert.Single(pipeline.Spool.PendingFiles());

        File.Delete(rejected);
        await pipeline.ReplayAsync();
        Assert.Empty(pipeline.Spool.PendingFiles());
        Assert.Contains($"{poison.Id:N}", Assert.Single(Directory.GetFiles(rejected)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnreadableFile_IsSetAsideAndDoesNotHoldBackTheRest()
    {
        _store.IsDown = true;
        await using var pipeline = new Pipeline(_store, _directory);
        await pipeline.StartAsync();
        await pipeline.Intake.EnqueueAsync(NewEvent());
        await File.WriteAllTextAsync(Path.Combine(_directory, "pending", "0.jsonl"), "{\"id\":", TestContext.Current.CancellationToken);
        _store.IsDown = false;

        await pipeline.ReplayAsync();

        Assert.Single(_store.Stored);
        Assert.Empty(pipeline.Spool.PendingFiles());
        Assert.Equal("0.jsonl", Path.GetFileName(Assert.Single(Directory.GetFiles(Path.Combine(_directory, "rejected")))));
    }

    [Fact]
    public async Task OldFile_IsSetAsideInsteadOfCountedTwice()
    {
        _store.IsDown = true;
        await using var pipeline = new Pipeline(_store, _directory);
        await pipeline.StartAsync();
        await pipeline.Intake.EnqueueAsync(NewEvent());
        _store.IsDown = false;
        pipeline.Clock.SetUtcNow(new DateTimeOffset(File.GetCreationTimeUtc(Assert.Single(pipeline.Spool.PendingFiles()))).AddDays(13.1));

        await pipeline.ReplayAsync();

        Assert.Empty(_store.Stored);
        Assert.Empty(pipeline.Spool.PendingFiles());
        Assert.Single(Directory.GetFiles(Path.Combine(_directory, "expired")));
    }

    [Fact]
    public async Task Append_KeepsWorkingWhileFilesAreReplayed()
    {
        await using var pipeline = new Pipeline(_store, _directory);
        var appended = Task.Run(async () =>
        {
            var results = new List<bool>();
            for (var index = 0; index < 300; index++)
            {
                results.Add(await pipeline.Spool.TryAppendAsync([NewEvent()]));
            }

            return results;
        }, TestContext.Current.CancellationToken);

        while (!appended.IsCompleted)
        {
            await pipeline.ReplayAsync();
        }

        Assert.All(await appended, Assert.True);
        await pipeline.ReplayAsync();
        Assert.Equal(300, _store.Stored.Count);
    }

    [Fact]
    public async Task FullSpool_AcceptsEventsAgainAfterAReplay()
    {
        await using var pipeline = new Pipeline(_store, _directory, maxSpoolBytes: 1);

        Assert.True(await pipeline.Spool.TryAppendAsync([NewEvent()]));
        Assert.False(await pipeline.Spool.TryAppendAsync([NewEvent()]));
        await pipeline.ReplayAsync();
        Assert.True(await pipeline.Spool.TryAppendAsync([NewEvent()]));
    }

    private async Task<CollectedEvent> SpoolPoisonAsync(Pipeline pipeline)
    {
        _store.IsDown = true;
        var poison = NewEvent();
        await pipeline.StartAsync();
        await pipeline.Intake.EnqueueAsync(poison);
        _store.IsDown = false;
        _store.Poison = poison.Id;
        return poison;
    }

    private static CollectedEvent NewEvent() => TestEvents.Accepted(new() { Url = "/", Id = Guid.NewGuid() });
}
