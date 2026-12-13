using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Domain.Boards;
using Visibeam.Domain.Events;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Boards;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;
using Visibeam.Web.Features.Boards;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Shares;

namespace Visibeam.Web.Tests.Shares;

[Trait("Category", "Docker")]
public sealed class SharedBoardTests(TestDatabase database)
{
    private const string HiddenPart = "Part about a secret";

    private readonly BoardService _boards = new(database.Sessions, TimeProvider.System);
    private readonly TestShares _shares = new(database);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ReportAddress Address => ReportAddress.Parse(new($"http://localhost/s/x?{ShareSite.Days}"));

    [Fact]
    public async Task Page_ShowsTheBoardAndNothingAroundIt()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var board = await CreateAsync(site);
        var secret = (await _boards.CreateAsync(site.Tenant.Access, new("Secret board", "", BoardLayout.Empty), Token)).Board!;
        var share = Paths.Share((await _shares.CreateAsync(site.Tenant, TestShares.Everything with { Properties = ["plan"] }, SharedTarget.Board(board.Id))).Slug);
        var client = host.CreateVisitor();

        var page = await client.GetStringAsync(share, Token);

        Assert.Contains("Monday numbers", page, StringComparison.Ordinal);
        Assert.Contains("Read this first", page, StringComparison.Ordinal);
        Assert.Contains("period-menu", page, StringComparison.Ordinal);
        string[] hidden =
        [
            HiddenPart, ShareSite.HiddenKey, ShareSite.HiddenGoal, ShareSite.OtherSite, ShareSite.Person, ShareSite.Workspace.ToLowerInvariant(), secret.Name, "=\"/w/", "/edit", "/shares",
            "data-command", "document.cookie", "__RequestVerificationToken",
        ];
        Assert.All(hidden, text => Assert.DoesNotContain(text, page, StringComparison.OrdinalIgnoreCase));
        foreach (var path in new[] { "/events", "/lists/pages", "/edit", "/shares", $"/boards/{secret.Id}", "/settings", "/export/lists.zip" })
        {
            using var response = await client.GetAsync(share + path, Token);
            Assert.Equal((path, HttpStatusCode.NotFound), (path, response.StatusCode));
        }

        var narrow = Paths.Share((await _shares.CreateAsync(site.Tenant, TestShares.Everything with { Range = "7d" }, SharedTarget.Board(board.Id))).Slug);
        Assert.DoesNotContain("period-menu", await client.GetStringAsync(narrow, Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Parts_HaveTheNumbersOfTheOwnerForTheirSitesOnly()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var theirs = await database.CreateTenantAsync();
        var board = await CreateAsync(site);
        var access = await _shares.OpenAsync(site.Tenant, TestShares.Everything with { Properties = ["plan"] }, SharedTarget.Board(board.Id));
        await using var scope = host.Services.CreateAsyncScope();
        var readings = scope.ServiceProvider.GetRequiredService<BoardReadings>();
        var (shown, owned) = (readings.Open(access, Address, "UTC", Token), readings.Open(site.Tenant.Access, Address, "UTC", Token));
        var unused = (await new SiteService(database.Sessions, new(), TimeProvider.System).CreateAsync(site.Tenant.Access, "Unused", "unused.example", Token)).Site!;

        foreach (var part in Parts(site, site.Tenant.SiteId).Where(static part => part.SiteId is not null))
        {
            var (mine, seen) = (await owned.LoadAsync(part), await shown.LoadAsync(part));
            Assert.Equal((part.Kind, PartProblem.None), (part.Kind, seen.Problem));
            Assert.Equal((part.Kind, Content(mine)), (part.Kind, Content(seen)));
            foreach (var other in new[] { unused.Id, theirs.SiteId })
            {
                Assert.Equal((part.Kind, PartProblem.SiteGone), (part.Kind, (await shown.LoadAsync(part with { SiteId = other })).Problem));
            }
        }

        Assert.Equal(PartProblem.ReportGone, (await shown.LoadAsync(new(Guid.NewGuid(), BoardPartKind.Goal) { SiteId = site.Tenant.SiteId, ReportId = site.SecretGoal })).Problem);
        var secret = await shown.LoadAsync(Property(site.Tenant.SiteId, ShareSite.HiddenKey));
        Assert.True(secret.Property!.Breakdown is null or { Rows.Count: 0 });
    }

    [Fact]
    public async Task EveryKindOfPart_IsCoveredByTheseTests()
    {
        var site = await ShareSite.CreateAsync(database);

        Assert.Equal(Enum.GetValues<BoardPartKind>(), Parts(site, site.Tenant.SiteId).Select(static part => part.Kind).Distinct().Order());
    }

    [Fact]
    public async Task Parts_StopWhenTheShareIsSwitchedOff()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var target = SharedTarget.Board((await CreateAsync(site)).Id);
        var share = await _shares.CreateAsync(site.Tenant, target: target);
        var access = (await _shares.Directory.OpenAsync(share.Slug, null, Token))!.Access!;
        await using var scope = host.Services.CreateAsyncScope();
        var reading = scope.ServiceProvider.GetRequiredService<BoardReadings>().Open(access, Address, "UTC", Token);
        var part = new BoardPart(Guid.NewGuid(), BoardPartKind.Figures) { SiteId = site.Tenant.SiteId };
        Assert.Equal(PartProblem.None, (await reading.LoadAsync(part)).Problem);

        await _shares.Service.SwitchAsync(site.Tenant.Access, target, share.Id, false, Token);

        Assert.Equal(PartProblem.Failed, (await reading.LoadAsync(part)).Problem);
        Assert.Null(await scope.ServiceProvider.GetRequiredService<SiteContexts>().OpenAsync(new ShareVisit(_shares.Directory, new(database.Sessions, TimeProvider.System)) { Token = share.Slug }, Token));
    }

    [Fact]
    public async Task Management_IsHiddenFromViewersAndOtherWorkspaces()
    {
        await using var host = new WebHost(database);
        var (mine, theirs) = (await ShareSite.CreateAsync(database), await ShareSite.CreateAsync(database));
        var (board, foreign) = (await CreateAsync(mine), await CreateAsync(theirs));
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, mine.Tenant));
        var page = Paths.BoardShares(mine.Tenant.Access.Slug, board.Id);

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(client, page));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, Paths.BoardShares(mine.Tenant.Access.Slug, foreign.Id)));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, Paths.BoardShares(theirs.Tenant.Access.Slug, foreign.Id)));
        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{mine.Tenant.PersonId}'");
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(client, page));
    }

    private static BoardPart Property(Guid siteId, string key) =>
        new(Guid.NewGuid(), BoardPartKind.Property) { SiteId = siteId, Event = "buy", Property = key, PropertyKind = PropertyKind.Text };

    private static BoardPart[] Parts(ShareSite site, Guid siteId) =>
    [
        .. new[] { BoardPartKind.Figures, BoardPartKind.Chart, BoardPartKind.Map, BoardPartKind.Weekly, BoardPartKind.Now, BoardPartKind.Revenue }
            .Select(kind => new BoardPart(Guid.NewGuid(), kind) { SiteId = siteId }),
        new(Guid.NewGuid(), BoardPartKind.Chart) { SiteId = siteId, Figure = BoardFigure.Events },
        new(Guid.NewGuid(), BoardPartKind.List) { SiteId = siteId, Field = FilterField.Path },
        new(Guid.NewGuid(), BoardPartKind.Campaigns) { SiteId = siteId, Field = FilterField.CampaignSource },
        new(Guid.NewGuid(), BoardPartKind.Vital) { SiteId = siteId, Vital = WebVital.Lcp },
        new(Guid.NewGuid(), BoardPartKind.Goal) { SiteId = siteId, ReportId = site.Goal },
        new(Guid.NewGuid(), BoardPartKind.Funnel) { SiteId = siteId, ReportId = site.Funnel },
        new(Guid.NewGuid(), BoardPartKind.Words) { Words = "Read this first" },
        Property(siteId, "plan"),
    ];

    private static string Content(PartData data) => JsonSerializer.Serialize(data with { Request = null, Now = data.Now is null ? null : new() { Totals = data.Now.Totals } });

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Token);
        return response.StatusCode;
    }

    private async Task<Storage.Configuration.Board> CreateAsync(ShareSite site)
    {
        BoardPart[] parts =
        [
            .. Parts(site, site.Tenant.SiteId),
            Property(site.Tenant.SiteId, ShareSite.HiddenKey),
            new(Guid.NewGuid(), BoardPartKind.Goal) { SiteId = site.Tenant.SiteId, ReportId = site.SecretGoal, Title = HiddenPart },
        ];
        var change = await _boards.CreateAsync(site.Tenant.Access, new("Monday numbers", "", new() { Parts = parts }), Token);
        return change.Board ?? throw new InvalidOperationException(change.Problem.ToString());
    }
}
