using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Ingestion.Recording;
using Visibeam.Storage.Recording;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Recording;

[Collection("Recording usage")]
public sealed class RecordingStoreTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Chunks_OfOneVisitMakeOneRecordingAndARepeatedChunkCountsOnce()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        var recordings = new RecordingBuilder(database, tenant);
        var (first, second) = (events.View(0), events.View(2, path: "/next"));
        await recordings.StoreAsync(first, second);

        Assert.Equal(RecordingAnswer.Stored, await recordings.ReplayAsync(first, 30));
        Assert.Equal(RecordingAnswer.Stored, await recordings.ReplayAsync(first, 30));
        Assert.Equal(RecordingAnswer.Stored, await recordings.ReplayAsync(first, 60, number: 1, from: 30));
        Assert.Equal(RecordingAnswer.Stored, await recordings.ReplayAsync(second, 20));

        Assert.Equal(1, await CountAsync(tenant, "recordings where chunks = 3 and moments = 6 and ended_at - started_at = interval '140 seconds' and"));
        Assert.Equal(3, await CountAsync(tenant, "recording_chunks where"));
        Assert.Equal(1, await CountAsync(tenant, "recordings where visit_id in (select visit_id from events) and bytes = (select sum(length(content)) from recording_chunks where recording_chunks.visit_id = recordings.visit_id) and"));
    }

    [Fact]
    public async Task Recording_EndsAtItsLongestDurationAndSize()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        var recordings = new RecordingBuilder(database, tenant, new() { LargestRecordingBytes = 60 });
        var view = events.View(0);
        await recordings.StoreAsync(view);

        Assert.Equal(RecordingAnswer.Stored, await recordings.ReplayAsync(view, 600));
        Assert.Equal(RecordingAnswer.Finished, await recordings.ReplayAsync(view, 601, number: 1));
        Assert.Equal(RecordingAnswer.Stored, await recordings.ReplayAsync(view, 60, number: 1));
        Assert.Equal(RecordingAnswer.Finished, await recordings.ReplayAsync(view, 60, number: 2));
        Assert.Equal(2, await CountAsync(tenant, "recording_chunks where"));
    }

    [Fact]
    public async Task Site_StoresNoMoreThanItsShareOfADay()
    {
        var tenant = await database.CreateTenantAsync();
        var recordings = new RecordingBuilder(database, tenant, new() { SiteBytesPerDay = 450 });
        var view = new EventBuilder(tenant).View(0);
        await recordings.StoreAsync(view);

        Assert.Equal(RecordingAnswer.StoredAndWantsPage, await recordings.AddAsync(view, RecordingBuilder.Click(view, 1, 1, 1), RecordingBuilder.Click(view, 2, 1, 1)));
        Assert.Equal(RecordingAnswer.SiteIsFull, await recordings.AddAsync(view, RecordingBuilder.Click(view, 3, 1, 1)));
        Assert.Equal(2, await CountAsync(tenant, "page_interactions where"));
    }

    [Fact]
    public async Task Interactions_BelongToTheViewAndKeepTheDeepestScroll()
    {
        var tenant = await database.CreateTenantAsync();
        var recordings = new RecordingBuilder(database, tenant);
        var view = new EventBuilder(tenant).View(0, path: "/long");
        await recordings.StoreAsync(view);

        foreach (var depth in new[] { 40, 80, 20 })
        {
            Assert.Equal(RecordingAnswer.StoredAndWantsPage, await recordings.AddAsync(view, RecordingBuilder.Scroll(view, depth), RecordingBuilder.Click(view, 1, depth, 1)));
        }

        Assert.Equal(1, await CountAsync(tenant, "page_interactions where number = 0 and depth = 80 and path = '/long' and width_class = 1 and"));
        Assert.Equal(1, await CountAsync(tenant, "page_interactions where number = 1 and x = 40 and"));
        Assert.Equal(RecordingAnswer.Stored, await recordings.KeepPageAsync(view));
        Assert.Equal(RecordingAnswer.Stored, await recordings.AddAsync(view, RecordingBuilder.Click(view, 2, 1, 1)));
        Assert.Equal(RecordingAnswer.StoredAndWantsPage, await recordings.AddAsync(view, RecordingBuilder.Click(view, 3, 1, 1, width: 390)));
    }

    [Fact]
    public async Task Pass_OfAViewThatIsNotStoredWritesNothing()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var recordings = new RecordingBuilder(database, mine);
        var view = new EventBuilder(mine).View(0);
        await recordings.StoreAsync(view);

        Assert.Equal(RecordingAnswer.UnknownView, await recordings.ReplayAsync(view with { Id = Guid.NewGuid() }, 10));
        Assert.Equal(RecordingAnswer.UnknownView, await recordings.ReplayAsync(view with { OccurredAt = view.OccurredAt.AddSeconds(1) }, 10));
        Assert.Equal(RecordingAnswer.UnknownView, await recordings.ReplayAsync(view with { SiteId = theirs.SiteId }, 10));
        Assert.Equal(RecordingAnswer.UnknownView, await recordings.AddAsync(view with { SiteId = theirs.SiteId }, RecordingBuilder.Click(view, 1, 1, 1)));
        Assert.Equal(RecordingAnswer.UnknownView, await recordings.KeepPageAsync(view with { SiteId = theirs.SiteId }));
        Assert.Equal(0, await CountAsync(mine, "recordings where") + await CountAsync(theirs, "recordings where"));
    }

    [Fact]
    public async Task Cleanup_RemovesWhatIsOlderThanTheSiteKeepsExceptSavedRecordings()
    {
        var (patient, brief) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        foreach (var tenant in new[] { patient, brief })
        {
            var recordings = new RecordingBuilder(database, tenant);
            var events = new EventBuilder(tenant);
            await recordings.FillAsync(events.View(0, Guid.CreateVersion7()));
            await recordings.FillAsync(events.View(0, Guid.CreateVersion7()));
            await recordings.FillAsync(events.View(60 * 24 * 5, Guid.CreateVersion7(), "/later"));
            await database.ExecuteAsync(
                $"update recordings set name = 'Kept', saved_at = now() where visit_id = (select visit_id from recordings where site_id = '{tenant.SiteId}' order by started_at limit 1)");
        }

        await new RecordingBuilder(database, brief).SwitchOnAsync(keepDays: 7);
        var clock = new FakeTimeProvider(EventBuilder.Start.AddDays(8));
        await new RecordingCleanup(database.Collector, clock, NullLogger<RecordingCleanup>.Instance).RunAsync(Token);

        Assert.Equal(3, await CountAsync(patient, "recordings where"));
        Assert.Equal(2, await CountAsync(brief, "recordings where"));
        Assert.Equal(2, await CountAsync(brief, "recording_chunks where"));
        Assert.Equal(1, await CountAsync(brief, "recordings where name = 'Kept' and"));
        Assert.Equal(6, await CountAsync(patient, "page_interactions where"));
        Assert.Equal(2, await CountAsync(brief, "page_interactions where path = '/later' and"));
        Assert.Equal((2, 1), (await CountAsync(patient, "page_snapshots where"), await CountAsync(brief, "page_snapshots where")));
    }

    private Task<long> CountAsync(TestTenant tenant, string from) =>
        database.ScalarAsync<long>($"select count(*) from {from} site_id = '{tenant.SiteId}'");
}
