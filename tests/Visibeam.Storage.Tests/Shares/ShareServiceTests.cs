using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Visibeam.Domain.Sharing;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Moving;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Shares;

public sealed class ShareServiceTests(TestDatabase database)
{
    private const string Password = "correct horse";

    private readonly TestShares _shares = new(database);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Share_IsFoundByItsTokenAndKnowsOnlyItsSite()
    {
        var tenant = await database.CreateTenantAsync("Secret");
        var draft = TestShares.Everything with { Properties = ["plan"], Range = "7d", AllowsFilters = false, TimeZone = "Asia/Tbilisi", Sections = [ShareSection.Events, ShareSection.Overview] };

        var share = await _shares.CreateAsync(tenant, draft);
        var opening = await _shares.Directory.OpenAsync(share.Slug.ToUpperInvariant(), null, Token);
        var access = opening!.Access!;

        Assert.Equal((share.Id, 28), (opening.ShareId, share.Slug.Length));
        Assert.Equal(("", "", false), (access.Name, access.Slug, access.CanManageSites));
        Assert.Equal((tenant.SiteId, null), (access.Share!.SiteId, access.Share.BoardId));
        Assert.Equal([ShareSection.Overview, ShareSection.Events], access.Share.Sections);
        Assert.Equal(("7d", false, "Asia/Tbilisi"), (access.Share.Range!.Code, access.Share.AllowsFilters, access.Share.TimeZone));
        Assert.Equal(["plan"], access.Share.Properties);
        Assert.Null(await _shares.Directory.OpenAsync("made-up", null, Token));
        Assert.Null(await _shares.Directory.OpenAsync("' or true --", null, Token));
    }

    [Fact]
    public async Task Password_IsNeededAndAChangedOneEndsTheOldProof()
    {
        var tenant = await database.CreateTenantAsync();
        var share = await _shares.CreateAsync(tenant, TestShares.Everything with { Password = Password });

        Assert.True((await _shares.Directory.OpenAsync(share.Slug, null, Token))!.NeedsPassword);
        Assert.True((await _shares.Directory.OpenAsync(share.Slug, "made-up", Token))!.NeedsPassword);
        Assert.Null(await _shares.Directory.ProveAsync(share.Slug, "wrong password", Token));
        Assert.Null(await _shares.Directory.ProveAsync("made-up", Password, Token));
        var proof = await _shares.Directory.ProveAsync(share.Slug, Password, Token);
        Assert.False((await _shares.Directory.OpenAsync(share.Slug, proof, Token))!.NeedsPassword);

        await _shares.Service.SaveAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, TestShares.Everything, Token);
        Assert.False((await _shares.Directory.OpenAsync(share.Slug, proof, Token))!.NeedsPassword);
        await _shares.Service.SaveAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, TestShares.Everything with { Password = "another password" }, Token);
        Assert.True((await _shares.Directory.OpenAsync(share.Slug, proof, Token))!.NeedsPassword);
        await _shares.Service.SaveAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, TestShares.Everything with { RemovesPassword = true }, Token);
        Assert.False((await _shares.Directory.OpenAsync(share.Slug, null, Token))!.NeedsPassword);
    }

    [Theory]
    [InlineData("update shares set is_on = false, revision = revision + 1 where id = '{0}'")]
    [InlineData("update shares set revision = revision + 1 where id = '{0}'")]
    [InlineData("update shares set last_day = current_date - 2 where id = '{0}'")]
    [InlineData("delete from shares where id = '{0}'")]
    public async Task OpenAccess_EndsWithAnyChange(string change)
    {
        var tenant = await database.CreateTenantAsync();
        var access = await _shares.OpenAsync(tenant);
        await using (await database.Sessions.OpenAsync(access, Token))
        {
        }

        await database.ExecuteAsync(change.Replace("{0}", access.Share!.Id.ToString(), StringComparison.Ordinal));

        await Assert.ThrowsAsync<AccessChangedException>(() => database.Sessions.OpenAsync(access, Token));
    }

    [Fact]
    public async Task Share_ClosesWhenSwitchedOffExpiredOrWithoutItsSite()
    {
        var tenant = await database.CreateTenantAsync();
        var today = DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().DateTime);
        var share = await _shares.CreateAsync(tenant);
        var heard = new List<Guid>();
        var signal = new ShareSignal();
        signal.Changed += heard.Add;
        var service = new ShareService(database.Sessions, signal, TimeProvider.System);

        Assert.Equal(ShareProblem.None, await service.SwitchAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, false, Token));
        Assert.Null(await _shares.Directory.OpenAsync(share.Slug, null, Token));
        Assert.Equal(ShareProblem.None, await service.SwitchAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, true, Token));
        Assert.NotNull(await _shares.Directory.OpenAsync(share.Slug, null, Token));
        await service.SaveAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, TestShares.Everything with { LastDay = today.AddDays(1) }, Token);
        Assert.NotNull(await _shares.Directory.OpenAsync(share.Slug, null, Token));
        await service.SaveAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, TestShares.Everything with { LastDay = today.AddDays(-1) }, Token);
        Assert.Null(await _shares.Directory.OpenAsync(share.Slug, null, Token));
        await service.SaveAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, TestShares.Everything, Token);
        await database.ExecuteAsync($"update sites set deleted_at = now() where id = '{tenant.SiteId}'");
        Assert.Null(await _shares.Directory.OpenAsync(share.Slug, null, Token));
        Assert.Equal(Enumerable.Repeat(share.Id, 5), heard);
    }

    [Fact]
    public async Task Drafts_AreChecked()
    {
        var tenant = await database.CreateTenantAsync();
        var taken = $"taken-{tenant.SiteId:N}";
        Assert.Equal(taken, (await _shares.CreateAsync(await database.CreateTenantAsync(), TestShares.Everything with { Slug = taken.ToUpperInvariant() })).Slug);

        Assert.Equal(ShareProblem.NameRequired, await ProblemAsync(tenant, TestShares.Everything with { Name = " " }));
        Assert.Equal(ShareProblem.InvalidSlug, await ProblemAsync(tenant, TestShares.Everything with { Slug = "a/b" }));
        Assert.Equal(ShareProblem.SlugTaken, await ProblemAsync(tenant, TestShares.Everything with { Slug = taken }));
        Assert.Equal(ShareProblem.PasswordTooShort, await ProblemAsync(tenant, TestShares.Everything with { Password = "short" }));
        Assert.Equal(ShareProblem.SectionRequired, await ProblemAsync(tenant, TestShares.Everything with { Sections = [] }));
        Assert.Equal(ShareProblem.SectionRequired, await ProblemAsync(tenant, TestShares.Everything with { Sections = [(ShareSection)99] }));
        Assert.Equal(ShareProblem.InvalidFrameOrigin, await ProblemAsync(tenant, TestShares.Everything with { FrameOrigins = ["https://a.example; script-src *"] }));
        Assert.Empty(await _shares.Service.ListAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), Token));
    }

    [Fact]
    public async Task Shares_AreManagedOnlyInsideTheWorkspaceAndNotByViewers()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var share = await _shares.CreateAsync(theirs);
        var viewer = new WorkspaceAccess(theirs.Access.WorkspaceId, "", "", WorkspaceRole.Viewer, theirs.PersonId);
        var visitor = (await _shares.Directory.OpenAsync(share.Slug, null, Token))!.Access!;

        foreach (var (access, expected) in new[] { (mine.Access, ShareProblem.NotFound), (viewer, ShareProblem.NotAllowed), (visitor, ShareProblem.NotAllowed) })
        {
            Assert.Empty(await _shares.Service.ListAsync(access, SharedTarget.Site(theirs.SiteId), Token));
            Assert.Equal(expected, (await _shares.Service.SaveAsync(access, SharedTarget.Site(theirs.SiteId), null, TestShares.Everything, Token)).Problem);
            Assert.Equal(expected, (await _shares.Service.SaveAsync(access, SharedTarget.Site(theirs.SiteId), share.Id, TestShares.Everything, Token)).Problem);
            Assert.Equal(expected, await _shares.Service.SwitchAsync(access, SharedTarget.Site(theirs.SiteId), share.Id, false, Token));
            Assert.Equal(expected, await _shares.Service.DeleteAsync(access, SharedTarget.Site(theirs.SiteId), share.Id, Token));
        }

        Assert.Equal(share.Revision, Assert.Single(await _shares.Service.ListAsync(theirs.Access, SharedTarget.Site(theirs.SiteId), Token)).Revision);
    }

    [Fact]
    public async Task AuditLog_NamesEveryChangeButNoAddress()
    {
        var tenant = await database.CreateTenantAsync();
        var share = await _shares.CreateAsync(tenant, TestShares.Everything with { Password = Password });
        await _shares.Service.SaveAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, TestShares.Everything with { Name = "Investors" }, Token);
        await _shares.Service.SwitchAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, false, Token);
        await _shares.Service.SwitchAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, true, Token);
        await _shares.Service.DeleteAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), share.Id, Token);

        await using var session = await database.Sessions.OpenAsync(tenant.Access, Token);
        var entries = await session.Configuration.AuditEntries.Where(entry => entry.WorkspaceId == tenant.Access.WorkspaceId).OrderBy(static entry => entry.Id).ToListAsync(Token);

        Assert.Equal(
            [AuditAction.ShareCreated, AuditAction.ShareChanged, AuditAction.ShareSwitchedOff, AuditAction.ShareSwitchedOn, AuditAction.ShareDeleted],
            entries.Select(static entry => entry.Action));
        Assert.Equal(("Board meeting", "Investors", "Board meeting"), (entries[0].Subject, entries[1].Subject, entries[1].Earlier));
        Assert.DoesNotContain(entries, entry => $"{entry.Subject}{entry.Earlier}{entry.Later}".Contains(share.Slug, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Share_FollowsItsSiteIntoAnotherWorkspace()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        await database.JoinAsync(theirs, mine.PersonId, WorkspaceRole.Manager);
        var share = await _shares.CreateAsync(mine);

        Assert.Equal(MoveProblem.None, await new SiteMove(database.Web, database.Sessions, database.Workspaces, new(), TimeProvider.System, NullLogger<SiteMove>.Instance).RequestAsync(mine.Access, mine.SiteId, theirs.Access.WorkspaceId, Token));

        Assert.Empty(await _shares.Service.ListAsync(mine.Access, SharedTarget.Site(mine.SiteId), Token));
        Assert.Equal(share.Id, Assert.Single(await _shares.Service.ListAsync(theirs.Access, SharedTarget.Site(mine.SiteId), Token)).Id);
        var opening = await _shares.Directory.OpenAsync(share.Slug, null, Token);
        Assert.Equal(theirs.Access.WorkspaceId, opening!.Access!.WorkspaceId);
    }

    private async Task<ShareProblem> ProblemAsync(TestTenant tenant, ShareDraft draft) =>
        (await _shares.Service.SaveAsync(tenant.Access, SharedTarget.Site(tenant.SiteId), null, draft, Token)).Problem;
}
