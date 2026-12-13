using Npgsql;
using Visibeam.Domain.Boards;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Boards;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Shares;

public sealed class BoardShareTests(TestDatabase database)
{
    private readonly TestShares _shares = new(database);
    private readonly BoardService _boards = new(database.Sessions, TimeProvider.System);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Session_ReadsTheSitesOfThePartsAndNoOthers()
    {
        var tenant = await ShareIsolationTests.FilledAsync(database, "mine");
        var foreign = await ShareIsolationTests.FilledAsync(database, "foreign");
        var (used, unused) = (await AddSiteAsync(tenant, "Used"), await AddSiteAsync(tenant, "Unused"));
        var board = await CreateAsync(tenant, tenant.SiteId, used);
        var other = await CreateAsync(tenant, unused);
        var access = await _shares.OpenAsync(tenant, target: SharedTarget.Board(board.Id));

        Assert.Equal("Shop,Used", await TextAsync(access, "select string_agg(name, ',' order by name) from sites"));
        Assert.Equal(board.Id.ToString(), await TextAsync(access, "select string_agg(id::text, ',') from boards"));
        Assert.Equal(tenant.SiteId.ToString(), await TextAsync(access, "select string_agg(distinct site_id::text, ',') from events"));
        Assert.Null(await _boards.FindAsync(access, other.Id, Token));

        await database.ExecuteAsync(
            $$"""update boards set layout = '{"parts":[{"id":"{{Guid.NewGuid()}}","kind":"Figures","siteId":"{{foreign.SiteId}}"}]}' where id = '{{board.Id}}'""");
        Assert.Null(await TextAsync(access, "select string_agg(name, ',') from sites"));
        Assert.Null(await TextAsync(access, "select string_agg(path, ',') from events"));
    }

    [Fact]
    public async Task Share_OfASiteReadsNoBoard()
    {
        var tenant = await database.CreateTenantAsync();
        await CreateAsync(tenant, tenant.SiteId);

        Assert.Equal("0", await TextAsync(await _shares.OpenAsync(tenant), "select count(*)::text from boards"));
    }

    [Fact]
    public async Task Share_EndsWithItsBoardAndWhenSwitchedOff()
    {
        var tenant = await database.CreateTenantAsync();
        var board = await CreateAsync(tenant, tenant.SiteId);
        var target = SharedTarget.Board(board.Id);
        var share = await _shares.CreateAsync(tenant, target: target);
        var access = (await _shares.Directory.OpenAsync(share.Slug, null, Token))!.Access!;

        Assert.Equal((board.Id, null), (access.Share!.BoardId, access.Share.SiteId));
        Assert.Empty(access.Share.Sections);
        Assert.False(access.Share.AllowsFilters || access.Share.ShowsNotes);
        await _shares.Service.SwitchAsync(tenant.Access, target, share.Id, false, Token);
        await Assert.ThrowsAsync<AccessChangedException>(() => _boards.FindAsync(access, board.Id, Token));
        await _shares.Service.SwitchAsync(tenant.Access, target, share.Id, true, Token);
        Assert.NotNull(await _shares.Directory.OpenAsync(share.Slug, null, Token));
        await _boards.DeleteAsync(tenant.Access, board.Id, Token);
        Assert.Null(await _shares.Directory.OpenAsync(share.Slug, null, Token));
    }

    [Fact]
    public async Task PersonalDashboardsAndForeignBoards_CannotBeShared()
    {
        var (mine, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var dashboard = (await _boards.SaveDashboardAsync(mine.Access, Layout(mine.SiteId), null, Token)).Board!;
        var foreign = await CreateAsync(theirs, theirs.SiteId);
        var board = await CreateAsync(mine, mine.SiteId);
        var share = await _shares.CreateAsync(mine, target: SharedTarget.Board(board.Id));

        foreach (var target in new[] { SharedTarget.Board(dashboard.Id), SharedTarget.Board(foreign.Id), SharedTarget.Site(board.Id), SharedTarget.Board(mine.SiteId) })
        {
            Assert.Equal(ShareProblem.NotFound, (await _shares.Service.SaveAsync(mine.Access, target, null, TestShares.Everything, Token)).Problem);
            Assert.Equal(ShareProblem.NotFound, await _shares.Service.DeleteAsync(mine.Access, target, share.Id, Token));
        }
    }

    [Fact]
    public async Task Board_CannotBeChangedThroughItsShare()
    {
        var tenant = await database.CreateTenantAsync();
        var board = await CreateAsync(tenant, tenant.SiteId);
        var access = await _shares.OpenAsync(tenant, target: SharedTarget.Board(board.Id));

        Assert.Equal(BoardProblem.NotAllowed, (await _boards.SaveAsync(access, board.Id, new("x", "", BoardLayout.Empty), board.UpdatedAt, Token)).Problem);
        Assert.Equal(BoardProblem.NotAllowed, (await _boards.CloneAsync(access, board.Id, "x", Token)).Problem);
        Assert.Equal(BoardProblem.NotAllowed, await _boards.DeleteAsync(access, board.Id, Token));
        Assert.Null(await _boards.FindDashboardAsync(access, Token));
        await Assert.ThrowsAsync<PostgresException>(() => TextAsync(access, "update boards set name = 'x' returning name"));
    }

    private static BoardLayout Layout(params Guid[] sites) =>
        new() { Parts = [.. sites.Select(static site => new BoardPart(Guid.NewGuid(), BoardPartKind.Figures) { SiteId = site })] };

    private async Task<Configuration.Board> CreateAsync(TestTenant tenant, params Guid[] sites) =>
        (await _boards.CreateAsync(tenant.Access, new("Monday", "", Layout(sites)), Token)).Board!;

    private async Task<Guid> AddSiteAsync(TestTenant tenant, string name) =>
        (await new TrackedAddressService(database.Sessions, TimeProvider.System).CreateAsync(tenant.Access, new(SiteKind.Link, name, null, "shop.example"), Token)).Site!.Id;

    private async Task<string?> TextAsync(WorkspaceAccess access, string sql)
    {
        await using var session = await database.Sessions.OpenAsync(access, Token);
        await using var command = session.Command(sql);
        return await command.ExecuteScalarAsync(Token) as string;
    }
}
