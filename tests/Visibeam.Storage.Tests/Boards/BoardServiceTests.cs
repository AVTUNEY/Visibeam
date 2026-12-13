using Visibeam.Domain.Boards;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Boards;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Boards;

public sealed class BoardServiceTests(TestDatabase database)
{
    private readonly BoardService _boards = new(database.Sessions, TimeProvider.System);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Board_IsCreatedChangedClonedAndDeleted()
    {
        var tenant = await database.CreateTenantAsync();
        BoardPart[] parts =
        [
            Part(BoardPartKind.Figures, tenant.SiteId) with { Width = BoardWidth.Full, Height = BoardHeight.Low },
            Part(BoardPartKind.List, tenant.SiteId) with { Field = FilterField.Path, Title = "Pages" },
            Part(BoardPartKind.Words, null) with { Words = "Read this first." },
        ];

        var created = (await _boards.CreateAsync(tenant.Access, new(" Monday ", " For the team ", Layout(parts)), Token)).Board!;
        var stored = (await _boards.FindAsync(tenant.Access, created.Id, Token))!;
        Assert.Equal(("Monday", "For the team"), (stored.Name, stored.Description));
        Assert.Equal(parts, stored.Layout.Parts);

        var changed = await _boards.SaveAsync(tenant.Access, stored.Id, new("Tuesday", "", Layout(parts[2], parts[0])), stored.UpdatedAt, Token);
        var clone = await _boards.CloneAsync(tenant.Access, stored.Id, "Copy of Tuesday", Token);
        Assert.Equal((BoardProblem.None, BoardProblem.None), (changed.Problem, clone.Problem));
        var all = await _boards.ListAsync(tenant.Access, Token);
        Assert.Equal(["Copy of Tuesday", "Tuesday"], all.Select(static board => board.Name));
        Assert.All(all, board => Assert.Equal([parts[2], parts[0]], board.Layout.Parts));

        Assert.Equal(BoardProblem.None, await _boards.DeleteAsync(tenant.Access, stored.Id, Token));
        Assert.Equal(clone.Board!.Id, Assert.Single(await _boards.ListAsync(tenant.Access, Token)).Id);
        Assert.Equal(BoardProblem.NotFound, await _boards.DeleteAsync(tenant.Access, stored.Id, Token));
    }

    [Fact]
    public async Task AnOldCopy_CannotReplaceNewerChanges()
    {
        var tenant = await database.CreateTenantAsync();
        var created = (await _boards.CreateAsync(tenant.Access, new("Monday", "", BoardLayout.Empty), Token)).Board!;
        var read = (await _boards.FindAsync(tenant.Access, created.Id, Token))!;

        Assert.Equal(BoardProblem.None, (await _boards.SaveAsync(tenant.Access, read.Id, new("Mine", "", BoardLayout.Empty), read.UpdatedAt, Token)).Problem);
        Assert.Equal(BoardProblem.Changed, (await _boards.SaveAsync(tenant.Access, read.Id, new("Theirs", "", BoardLayout.Empty), read.UpdatedAt, Token)).Problem);
        Assert.Equal("Mine", (await _boards.FindAsync(tenant.Access, read.Id, Token))!.Name);
    }

    [Fact]
    public async Task Mistakes_AreNamed()
    {
        var tenant = await database.CreateTenantAsync();
        var figures = Part(BoardPartKind.Figures, tenant.SiteId);
        foreach (var (name, description, layout, problem) in new (string, string, BoardLayout, BoardProblem)[]
        {
            (" ", "", BoardLayout.Empty, BoardProblem.NameRequired),
            (new('x', 101), "", BoardLayout.Empty, BoardProblem.NameRequired),
            ("x", new('x', 501), BoardLayout.Empty, BoardProblem.DescriptionTooLong),
            ("x", "", Layout([.. Enumerable.Range(0, 31).Select(_ => Part(BoardPartKind.Figures, tenant.SiteId))]), BoardProblem.TooManyParts),
            ("x", "", Layout(figures, figures), BoardProblem.PartIncomplete),
            ("x", "", Layout(figures with { SiteId = null }), BoardProblem.PartIncomplete),
            ("x", "", Layout(figures with { Kind = (BoardPartKind)99 }), BoardProblem.PartIncomplete),
            ("x", "", Layout(figures with { Width = (BoardWidth)5 }), BoardProblem.PartIncomplete),
            ("x", "", Layout(figures with { Kind = BoardPartKind.Goal }), BoardProblem.PartIncomplete),
            ("x", "", Layout(Part(BoardPartKind.Words, null)), BoardProblem.PartIncomplete),
            ("x", "", Layout(Part(BoardPartKind.List, tenant.SiteId) with { Field = FilterField.DistinctId }), BoardProblem.PartForeign),
        })
        {
            Assert.Equal(problem, (await _boards.CreateAsync(tenant.Access, new(name, description, layout), Token)).Problem);
        }

        Assert.Empty(await _boards.ListAsync(tenant.Access, Token));
    }

    [Fact]
    public async Task Parts_OfALinkCannotShowWhatOnlyAWebsiteHas()
    {
        var tenant = await database.CreateTenantAsync();
        var addresses = new TrackedAddressService(database.Sessions, TimeProvider.System);
        var link = (await addresses.CreateAsync(tenant.Access, new(SiteKind.Link, "Letter", null, "https://shop.example/"), Token)).Site!;

        Assert.Equal(BoardProblem.None, await CreateAsync(tenant.Access, Part(BoardPartKind.Weekly, link.Id), Part(BoardPartKind.Now, link.Id), Part(BoardPartKind.Map, tenant.SiteId)));
        Assert.Equal(BoardProblem.PartForeign, await CreateAsync(tenant.Access, Part(BoardPartKind.List, link.Id) with { Field = FilterField.Path }));
        Assert.Equal(BoardProblem.PartForeign, await CreateAsync(tenant.Access, Part(BoardPartKind.Revenue, link.Id)));
    }

    [Fact]
    public async Task APart_OfADeletedSiteDoesNotKeepTheBoardFromBeingSaved()
    {
        var tenant = await database.CreateTenantAsync();
        var part = Part(BoardPartKind.Figures, tenant.SiteId);
        await _boards.CreateAsync(tenant.Access, new("Monday", "", Layout(part)), Token);
        await database.ExecuteAsync($"update sites set deleted_at = now() where id = '{tenant.SiteId}'");
        var board = Assert.Single(await _boards.ListAsync(tenant.Access, Token));

        Assert.Equal(BoardProblem.None, (await _boards.SaveAsync(tenant.Access, board.Id, new("Renamed", "", board.Layout), board.UpdatedAt, Token)).Problem);
        Assert.Equal(BoardProblem.PartForeign, await CreateAsync(tenant.Access, part));
    }

    [Fact]
    public async Task Viewers_LookButChangeOnlyTheirOwnDashboard()
    {
        var tenant = await database.CreateTenantAsync();
        var board = (await _boards.CreateAsync(tenant.Access, new("Monday", "", BoardLayout.Empty), Token)).Board!;
        await database.ExecuteAsync($"update memberships set role = {(int)WorkspaceRole.Viewer} where person_id = '{tenant.PersonId}'");
        var viewer = (await database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, Token))!;

        Assert.Single(await _boards.ListAsync(viewer, Token));
        Assert.Equal(BoardProblem.NotAllowed, await CreateAsync(viewer));
        Assert.Equal(BoardProblem.NotAllowed, (await _boards.SaveAsync(viewer, board.Id, new("x", "", BoardLayout.Empty), board.UpdatedAt, Token)).Problem);
        Assert.Equal(BoardProblem.NotAllowed, (await _boards.CloneAsync(viewer, board.Id, "x", Token)).Problem);
        Assert.Equal(BoardProblem.NotAllowed, await _boards.DeleteAsync(viewer, board.Id, Token));
        Assert.Equal(BoardProblem.None, (await _boards.SaveDashboardAsync(viewer, Layout(Part(BoardPartKind.Now, tenant.SiteId)), null, Token)).Problem);
    }

    [Fact]
    public async Task AnotherWorkspace_CanNeitherSeeNorChangeBoards_NorUseItsSites()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var board = (await _boards.CreateAsync(theirs.Access, new("Secret", "", Layout(Part(BoardPartKind.Figures, theirs.SiteId))), Token)).Board!;
        var reports = new SavedReportService(database.Sessions, TimeProvider.System);
        var goal = (await reports.SaveAsync(
            theirs.Access, theirs.SiteId, null, Domain.Behaviour.SavedReportKind.Goal, "x", Domain.Behaviour.SavedReportDefinition.Goal(new(CohortActionKind.Page, "/")), Token)).Report!;

        Assert.Empty(await _boards.ListAsync(mine.Access, Token));
        Assert.Null(await _boards.FindAsync(mine.Access, board.Id, Token));
        Assert.Equal(BoardProblem.NotFound, (await _boards.SaveAsync(mine.Access, board.Id, new("x", "", BoardLayout.Empty), board.UpdatedAt, Token)).Problem);
        Assert.Equal(BoardProblem.NotFound, (await _boards.CloneAsync(mine.Access, board.Id, "x", Token)).Problem);
        Assert.Equal(BoardProblem.NotFound, await _boards.DeleteAsync(mine.Access, board.Id, Token));
        Assert.Equal(BoardProblem.PartForeign, await CreateAsync(mine.Access, Part(BoardPartKind.Figures, theirs.SiteId)));
        Assert.Equal(BoardProblem.PartForeign, await CreateAsync(mine.Access, Part(BoardPartKind.Goal, mine.SiteId) with { ReportId = goal.Id }));
        Assert.Equal(BoardProblem.PartForeign, (await _boards.SaveDashboardAsync(mine.Access, Layout(Part(BoardPartKind.Figures, theirs.SiteId)), null, Token)).Problem);
        Assert.Equal("Secret", Assert.Single(await _boards.ListAsync(theirs.Access, Token)).Name);
    }

    [Fact]
    public async Task Dashboard_IsSeenOnlyByItsPerson()
    {
        var tenant = await database.CreateTenantAsync();
        var colleague = await JoinAsync(tenant);
        var saved = (await _boards.SaveDashboardAsync(tenant.Access, Layout(Part(BoardPartKind.Figures, tenant.SiteId)), null, Token)).Board!;

        Assert.Single((await _boards.FindDashboardAsync(tenant.Access, Token))!.Layout.Parts);
        Assert.Null(await _boards.FindDashboardAsync(colleague, Token));
        Assert.Empty(await _boards.ListAsync(tenant.Access, Token));
        Assert.Null(await _boards.FindAsync(tenant.Access, saved.Id, Token));
        Assert.Equal(BoardProblem.NotFound, await _boards.DeleteAsync(tenant.Access, saved.Id, Token));
        await using var session = await database.Sessions.OpenAsync(colleague, Token);
        await using var count = session.Command("select count(*) from boards");
        Assert.Equal(0L, await count.ExecuteScalarAsync(Token));
        await using var take = session.Command($"update boards set person_id = null where id = '{saved.Id}'");
        Assert.Equal(0, await take.ExecuteNonQueryAsync(Token));
    }

    [Fact]
    public async Task Dashboard_IsOnePerPersonAndKeepsNewerChanges()
    {
        var tenant = await database.CreateTenantAsync();
        Assert.Equal(BoardProblem.None, (await _boards.SaveDashboardAsync(tenant.Access, BoardLayout.Empty, null, Token)).Problem);
        Assert.Equal(BoardProblem.Changed, (await _boards.SaveDashboardAsync(tenant.Access, BoardLayout.Empty, null, Token)).Problem);
        var read = (await _boards.FindDashboardAsync(tenant.Access, Token))!;
        Assert.Equal(BoardProblem.None, (await _boards.SaveDashboardAsync(tenant.Access, BoardLayout.Empty, read.UpdatedAt, Token)).Problem);
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from boards where workspace_id = '{tenant.Access.WorkspaceId}'"));
    }

    private static BoardPart Part(BoardPartKind kind, Guid? siteId) => new(Guid.NewGuid(), kind) { SiteId = siteId };

    private static BoardLayout Layout(params BoardPart[] parts) => new() { Parts = parts };

    private async Task<BoardProblem> CreateAsync(WorkspaceAccess access, params BoardPart[] parts) =>
        (await _boards.CreateAsync(access, new("Board", "", Layout(parts)), Token)).Problem;

    private async Task<WorkspaceAccess> JoinAsync(TestTenant tenant)
    {
        var personId = Guid.CreateVersion7();
        await database.ExecuteAsync($"insert into people (id, email, display_name, password_hash, created_at) values ('{personId}', '{personId}', 'Test', 'x', now())");
        await database.ExecuteAsync(
            $"insert into memberships (workspace_id, person_id, role, created_at) values ('{tenant.Access.WorkspaceId}', '{personId}', {(int)WorkspaceRole.Owner}, now())");
        return (await database.Workspaces.FindAsync(personId, tenant.Access.Slug, Token))!;
    }
}
