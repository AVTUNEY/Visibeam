using Visibeam.Domain.Recording;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Recording;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Recording;

public sealed class RecorderServiceTests(TestDatabase database)
{
    private static readonly RecorderSettings _on = new()
    {
        Replay = true,
        Heatmap = true,
        ReplayRate = 40,
        HeatmapRate = 100,
        Masking = MaskingLevel.Moderate,
        LongestSeconds = 120,
        LeftOut = ".a\n#b > p",
        KeepDays = 7,
    };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Recorder_IsOffAndStrictUntilSomebodySwitchesItOn()
    {
        var tenant = await database.CreateTenantAsync();
        var service = new RecorderService(database.Sessions, TimeProvider.System);

        var before = await service.FindAsync(tenant.Access, tenant.SiteId, Token);
        Assert.Null(await CollectedAsync(tenant));
        Assert.Equal(RecorderProblem.None, await service.ChangeAsync(tenant.Access, tenant.SiteId, _on, Token));
        var saved = _on with { LeftOut = ".a, #b > p" };

        Assert.Equal((false, MaskingLevel.Strict), (before.IsOn, before.Masking));
        Assert.Equal(saved, await service.FindAsync(tenant.Access, tenant.SiteId, Token));
        Assert.Equal(saved, await CollectedAsync(tenant));
        Assert.Equal(RecorderProblem.None, await service.ChangeAsync(tenant.Access, tenant.SiteId, saved with { Replay = false, Heatmap = false }, Token));
        Assert.Null(await CollectedAsync(tenant));
    }

    [Fact]
    public async Task Change_NeedsTheRoleTheWorkspaceAndSensibleValues()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var viewer = new WorkspaceAccess(mine.Access.WorkspaceId, "", "", WorkspaceRole.Viewer);
        var service = new RecorderService(database.Sessions, TimeProvider.System);

        Assert.Equal(RecorderProblem.NotAllowed, await service.ChangeAsync(viewer, mine.SiteId, _on, Token));
        Assert.Equal(RecorderProblem.NotFound, await service.ChangeAsync(mine.Access, theirs.SiteId, _on, Token));
        Assert.Equal(RecorderProblem.InvalidRate, await service.ChangeAsync(mine.Access, mine.SiteId, _on with { ReplayRate = 0 }, Token));
        Assert.Equal(RecorderProblem.InvalidLength, await service.ChangeAsync(mine.Access, mine.SiteId, _on with { LongestSeconds = 5 }, Token));
        Assert.Equal(RecorderProblem.InvalidDays, await service.ChangeAsync(mine.Access, mine.SiteId, _on with { KeepDays = 400 }, Token));
        Assert.Equal(RecorderProblem.InvalidSelector, await service.ChangeAsync(mine.Access, mine.SiteId, _on with { LeftOut = ".a[" }, Token));
        await service.ChangeAsync(theirs.Access, theirs.SiteId, _on, Token);
        Assert.Equal(RecorderSettings.Off, await service.FindAsync(mine.Access, theirs.SiteId, Token));
        Assert.Null(await CollectedAsync(mine));
    }

    [Fact]
    public async Task Recordings_AreSavedReleasedAndDeletedOnlyByMembersOfTheWorkspace()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        await new RecordingBuilder(database, theirs).FillAsync(new EventBuilder(theirs).View(0));
        var visit = await database.ScalarAsync<Guid>($"select visit_id from recordings where site_id = '{theirs.SiteId}'");
        var viewer = new WorkspaceAccess(theirs.Access.WorkspaceId, "", "", WorkspaceRole.Viewer);
        var service = new RecordingService(database.Sessions, TimeProvider.System);

        Assert.Equal(RecordingChange.NotFound, await service.SaveAsync(mine.Access, theirs.SiteId, visit, "Mine", Token));
        Assert.Equal(RecordingChange.NotFound, await service.DeleteAsync(mine.Access, theirs.SiteId, visit, Token));
        Assert.Equal(RecordingChange.NotAllowed, await service.SaveAsync(viewer, theirs.SiteId, visit, "Viewer", Token));
        Assert.Equal(RecordingChange.NotAllowed, await service.DeleteAsync(viewer, theirs.SiteId, visit, Token));
        Assert.Equal(RecordingChange.InvalidName, await service.SaveAsync(theirs.Access, theirs.SiteId, visit, " ", Token));
        Assert.Equal(RecordingChange.Done, await service.SaveAsync(theirs.Access, theirs.SiteId, visit, " Checkout ", Token));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from recordings where visit_id = '{visit}' and name = 'Checkout' and saved_at is not null"));
        Assert.Equal(RecordingChange.Done, await service.ReleaseAsync(theirs.Access, theirs.SiteId, visit, Token));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from recordings where visit_id = '{visit}' and name is null and saved_at is null"));
        Assert.Equal(RecordingChange.Done, await service.DeleteAsync(theirs.Access, theirs.SiteId, visit, Token));
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from recording_chunks where site_id = '{theirs.SiteId}'"));
    }

    private async Task<RecorderSettings?> CollectedAsync(TestTenant tenant) =>
        (await new PostgresSiteSource(database.Collector, TimeProvider.System).LoadAsync(Token)).Single(site => site.Id == tenant.SiteId).Recorder;
}
