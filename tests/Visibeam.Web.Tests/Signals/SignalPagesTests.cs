using System.Net;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Signals;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Signals;

[Trait("Category", "Docker")]
public sealed class SignalPagesTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Preview_IsShownInBothLanguagesAndOnlyToMembersWhoManage()
    {
        await using var host = new WebHost(database);
        var (theirs, schedule) = await ScheduledAsync();
        var mine = await database.CreateTenantAsync();
        var (owner, stranger) = (host.CreateVisitor(await TestPeople.SignInAsync(database, theirs)), host.CreateVisitor(await TestPeople.SignInAsync(database, mine)));
        var preview = Paths.SchedulePreview(theirs.Access.Slug, theirs.SiteId, schedule.Id);

        Assert.Contains("Shop: your week", await owner.GetStringAsync(preview + "?language=en", Token), StringComparison.Ordinal);
        Assert.Contains("lang=\"ka\"", await owner.GetStringAsync(preview + "?language=ka", Token), StringComparison.Ordinal);
        Assert.StartsWith("Shop: your week", await owner.GetStringAsync(preview + "?language=en&format=text", Token), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(stranger, preview));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(stranger, Paths.SchedulePreview(mine.Access.Slug, theirs.SiteId, schedule.Id)));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(stranger, Paths.SchedulePreview(mine.Access.Slug, mine.SiteId, schedule.Id)));
        Assert.Equal(HttpStatusCode.Redirect, await StatusAsync(host.CreateVisitor(), preview));
        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{theirs.PersonId}'");
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(owner, preview));
    }

    [Fact]
    public async Task UnsubscribeLink_AsksFirstAndWorksWithoutSigningIn()
    {
        await using var host = new WebHost(database);
        var (tenant, schedule) = await ScheduledAsync();
        var visitor = host.CreateVisitor();
        var subscription = new Subscription(SubscriptionKind.Report, tenant.Access.WorkspaceId, schedule.Id, tenant.PersonId);
        var link = Paths.Unsubscribe(await new SubscriptionService(database.Web, database.Sessions).TokenAsync(subscription, Token));

        Assert.Contains($"action=\"{link}\"", await visitor.GetStringAsync(link, Token), StringComparison.Ordinal);
        Assert.Equal(1, await RecipientsAsync(tenant));
        Assert.Equal(HttpStatusCode.Redirect, await PostAsync(visitor, link, []));
        Assert.Equal(0, await RecipientsAsync(tenant));
        Assert.DoesNotContain("<form method=\"post\" action=\"/unsubscribe", await visitor.GetStringAsync(link, Token), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, await PostAsync(visitor, link, new() { ["List-Unsubscribe"] = "One-Click" }));
        Assert.Equal(HttpStatusCode.NotFound, await PostAsync(visitor, link[..^2] + "AA", []));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(visitor, link[..^2] + "AA"));
    }

    [Fact]
    public async Task Viewers_SeeTheRulesButNoWayToChangeThem()
    {
        await using var host = new WebHost(database);
        var site = await TestSite.CreateAsync(database);
        var tenant = site.Tenant;
        await site.StoreAsync(site.Events.View(0));
        await new AlertService(database.Sessions, TimeProvider.System).SaveAsync(
            tenant.Access, tenant.SiteId, null, new(new(AlertMetric.Views, null, AlertTest.Above, 7, AlertPeriod.Day), [tenant.PersonId]), TimeZoneInfo.Utc, Token);
        var client = host.CreateVisitor(await TestPeople.SignInAsync(database, tenant));
        var page = Paths.Alerts(tenant.Access.Slug, tenant.SiteId);

        Assert.Contains("edit=new", await client.GetStringAsync(page, Token), StringComparison.Ordinal);
        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{tenant.PersonId}'");
        var seen = await client.GetStringAsync(page, Token);

        Assert.Contains("Page views above 7 in a day", seen, StringComparison.Ordinal);
        Assert.DoesNotContain("edit=", seen, StringComparison.Ordinal);
        Assert.DoesNotContain("alert-metric", await client.GetStringAsync(page + "?edit=new", Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChosenLanguage_IsRememberedForTheMailOfThatPerson()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var other = await database.CreateTenantAsync();
        var session = await TestPeople.SignInAsync(database, tenant);
        var (cookie, token) = await TestForms.OpenAsync(host.CreateVisitor(session), Paths.NewSite(tenant.Access.Slug));
        using var request = new HttpRequestMessage(HttpMethod.Post, Paths.Language);
        request.Headers.Add("Cookie", $"session={session}; {cookie}");
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["language"] = "ka", [TestForms.TokenField] = token });

        using var response = await host.CreateVisitor().SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("ka", await database.ScalarAsync<string>($"select culture from people where id = '{tenant.PersonId}'"));
        Assert.Equal("", await database.ScalarAsync<string>($"select coalesce(culture, '') from people where id = '{other.PersonId}'"));
    }

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Token);
        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> PostAsync(HttpClient client, string path, Dictionary<string, string> fields)
    {
        using var form = new FormUrlEncodedContent(fields);
        using var response = await client.PostAsync(path, form, Token);
        return response.StatusCode;
    }

    private async Task<int> RecipientsAsync(TestTenant tenant) =>
        Assert.Single(await new ReportScheduleService(database.Sessions, TimeProvider.System).ListAsync(tenant.Access, tenant.SiteId, Token)).Recipients.Length;

    private async Task<(TestTenant Tenant, ReportSchedule Schedule)> ScheduledAsync()
    {
        var tenant = await database.CreateTenantAsync();
        var schedules = new ReportScheduleService(database.Sessions, TimeProvider.System);
        await schedules.SaveAsync(tenant.Access, tenant.SiteId, null, new(ReportRhythm.Weekly, 8, [tenant.PersonId]), TimeZoneInfo.Utc, Token);
        return (tenant, Assert.Single(await schedules.ListAsync(tenant.Access, tenant.SiteId, Token)));
    }
}
