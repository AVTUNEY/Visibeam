using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Domain.Boards;
using Visibeam.Domain.Events;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Boards;
using Visibeam.Testing;
using Visibeam.Web.Features.Boards;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Tests;

[Trait("Category", "Docker")]
public sealed class BoardPagesTests(TestDatabase database)
{
    private readonly BoardService _boards = new(database.Sessions, TimeProvider.System);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pages_OfAnotherWorkspaceLookLikeTheyDoNotExist()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync("Mine");
        var theirs = await database.CreateTenantAsync("Theirs");
        var board = (await _boards.CreateAsync(theirs.Access, new("their-secret", "", BoardLayout.Empty), Token)).Board!;
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine));

        foreach (var path in new[]
        {
            Paths.Boards(theirs.Access.Slug),
            Paths.NewBoard(theirs.Access.Slug),
            Paths.Dashboard(theirs.Access.Slug),
            Paths.Edited(Paths.Dashboard(theirs.Access.Slug)),
            Paths.Board(theirs.Access.Slug, board.Id),
            Paths.Board(mine.Access.Slug, board.Id),
            Paths.Edited(Paths.Board(theirs.Access.Slug, board.Id)),
            Paths.Edited(Paths.Board(mine.Access.Slug, board.Id)),
        })
        {
            using var response = await client.GetAsync(path, Token);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.DoesNotContain("their-secret", await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        }

        Assert.DoesNotContain("their-secret", await client.GetStringAsync(Paths.Boards(mine.Access.Slug), Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Viewers_SeeBoardsWithoutTheWaysToChangeThem()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var board = (await _boards.CreateAsync(tenant.Access, new("Monday", "", BoardLayout.Empty), Token)).Board!;
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, tenant));
        var (view, edit) = (Paths.Board(tenant.Access.Slug, board.Id), Paths.Edited(Paths.Board(tenant.Access.Slug, board.Id)));
        Assert.Contains(edit, await client.GetStringAsync(view, Token), StringComparison.Ordinal);

        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{tenant.PersonId}'");

        Assert.DoesNotContain(edit, await client.GetStringAsync(view, Token), StringComparison.Ordinal);
        var list = await client.GetStringAsync(Paths.Boards(tenant.Access.Slug), Token);
        Assert.Contains("Monday", list, StringComparison.Ordinal);
        Assert.DoesNotContain(edit, list, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, edit));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, Paths.NewBoard(tenant.Access.Slug)));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(client, Paths.Edited(Paths.Dashboard(tenant.Access.Slug))));
    }

    [Fact]
    public async Task APart_NeverShowsASiteOfAnotherWorkspace_EvenIfItsIdIsStoredByHand()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync("Mine");
        var theirs = await TestSite.CreateAsync(database);
        await theirs.StoreAsync(theirs.Events.View(0, path: "/their-secret"), theirs.Events.Custom(1, "buy") with { Properties = [new("size", PropertyKind.Text, "x")] });
        var board = (await _boards.CreateAsync(mine.Access, new("Monday", "", BoardLayout.Empty), Token)).Board!;
        await database.ExecuteAsync(
            $$"""update boards set layout = '{"parts":[{"id":"{{Guid.NewGuid()}}","kind":"List","siteId":"{{theirs.Tenant.SiteId}}","field":"Path"}]}' where id = '{{board.Id}}'""");
        var stored = Assert.Single((await _boards.FindAsync(mine.Access, board.Id, Token))!.Layout.Parts);
        Assert.Equal(theirs.Tenant.SiteId, stored.SiteId);
        await using var scope = host.Services.CreateAsyncScope();
        var reading = scope.ServiceProvider.GetRequiredService<BoardReadings>().Open(mine.Access, Address, "UTC", Token);

        foreach (var kind in Enum.GetValues<BoardPartKind>().Where(BoardPartRules.NeedsSite))
        {
            var data = await reading.LoadAsync(stored with { Kind = kind, ReportId = Guid.NewGuid(), Event = "buy", Property = "size", PropertyKind = PropertyKind.Text, Vital = WebVital.Lcp });
            Assert.Equal((PartProblem.SiteGone, null), (data.Problem, data.Request));
        }
    }

    [Fact]
    public async Task Parts_ShowTheNumbersOfTheirOwnSite()
    {
        await using var host = new WebHost(database);
        var first = await TestSite.CreateAsync(database);
        await first.StoreAsync(first.Events.View(0, path: "/a"), first.Events.View(1, path: "/b"), first.Events.Custom(2, "buy") with { Revenue = new(5, "EUR") });
        await using var scope = host.Services.CreateAsyncScope();
        var reading = scope.ServiceProvider.GetRequiredService<BoardReadings>().Open(first.Tenant.Access, Address, "UTC", Token);
        Task<PartData> LoadAsync(BoardPart part) => reading.LoadAsync(part with { SiteId = first.Tenant.SiteId });

        var figures = await LoadAsync(new(Guid.NewGuid(), BoardPartKind.Figures));
        Assert.Equal((1L, 2L), (figures.Overview!.Headline!.Visitors, figures.Overview.Headline.Views));
        var pages = await LoadAsync(new(Guid.NewGuid(), BoardPartKind.List) { Field = FilterField.Path });
        Assert.Equal(["/a", "/b"], Assert.Single(pages.Overview!.Lists).Value!.Select(static row => row.Value));
        var events = await LoadAsync(new(Guid.NewGuid(), BoardPartKind.Chart) { Figure = BoardFigure.Events });
        Assert.Equal((1L, 1L), (events.Events!.Totals!.Events, events.Events.Series!.Sum(static point => point.Events)));
        var revenue = await LoadAsync(new(Guid.NewGuid(), BoardPartKind.Revenue));
        Assert.Equal(("EUR", 5m), (revenue.Revenue!.Currency, revenue.Revenue.Totals!.Sum));
        var goal = await LoadAsync(new(Guid.NewGuid(), BoardPartKind.Goal) { ReportId = Guid.NewGuid() });
        Assert.Equal(PartProblem.ReportGone, goal.Problem);
        var nothing = await LoadAsync(new(Guid.NewGuid(), BoardPartKind.List));
        Assert.Equal(PartProblem.NotSuited, nothing.Problem);
    }

    private static ReportAddress Address => ReportAddress.Parse(new("http://localhost/w/x/boards/y?range=2026-03-10..2026-03-10"));

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Token);
        return response.StatusCode;
    }
}
