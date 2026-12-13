using System.Net;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Plans;

[Trait("Category", "Docker")]
public sealed class PlanPagesTests(TestDatabase database)
{
    private static readonly Dictionary<string, string> _paid = new()
    {
        ["Billing:Provider"] = "local",
        ["Plans:Standard"] = "free",
        ["Plans:Offered:free:MonthlyEvents"] = "1000",
        ["Plans:Offered:free:Names:en"] = "Free",
        ["Plans:Offered:team:MonthlyEvents"] = "50000",
        ["Plans:Offered:team:KeptDays"] = "365",
        ["Plans:Offered:team:Names:en"] = "Team",
        ["Plans:Offered:team:Price"] = "20 EUR",
        ["Plans:Offered:team:Features:0"] = "WhiteLabel",
    };

    [Fact]
    public async Task Owner_ChoosesAPlanAndPaysWithTheStandIn()
    {
        await using var host = new WebHost(database, _paid);
        var tenant = await database.CreateTenantAsync();
        var me = await TestPosts.SignInAsync(host, database, tenant);
        var slug = tenant.Access.Slug;
        Assert.Equal(HttpStatusCode.OK, await me.StatusAsync(Paths.Account));
        await database.ExecuteAsync(
            $"insert into workspace_billing (workspace_id, plan, plan_since, state, changed_at) values ('{tenant.Access.WorkspaceId}', 'free', now(), 1, now())");

        Assert.Contains("Your plan: Free", await me.ReadAsync(Paths.Plan(slug)), StringComparison.Ordinal);
        Assert.Contains("keeps data for 365 days", await me.ReadAsync(Paths.ChoosePlan(slug, "team")), StringComparison.Ordinal);
        Assert.EndsWith(Paths.PretendPayment(slug, "team"), (await me.PostAsync(Paths.ChoosePlan(slug, "team"), "choose", new Dictionary<string, string>())).Location, StringComparison.Ordinal);
        Assert.EndsWith(Paths.Plan(slug), (await me.PostAsync(Paths.PretendPayment(slug, "team"), "pay", new Dictionary<string, string>())).Location, StringComparison.Ordinal);
        Assert.Contains("Your plan: Team", await me.ReadAsync(Paths.Plan(slug)), StringComparison.Ordinal);

        await me.PostAsync(Paths.PretendPayment(slug, "team"), "fail", new Dictionary<string, string>());
        Assert.Contains("The payment is overdue", await me.ReadAsync(Paths.Workspace(slug)), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.ChoosePlan(slug, "missing")));
    }

    [Fact]
    public async Task OtherRolesAndOtherWorkspaces_CannotPayOrLook()
    {
        await using var host = new WebHost(database, _paid);
        var (tenant, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var manager = tenant with { PersonId = await database.AddPersonAsync() };
        await database.JoinAsync(tenant, manager.PersonId, WorkspaceRole.Manager);
        var member = tenant with { PersonId = await database.AddPersonAsync() };
        await database.JoinAsync(tenant, member.PersonId, WorkspaceRole.Member);
        var asManager = await TestPosts.SignInAsync(host, database, manager);
        var asMember = await TestPosts.SignInAsync(host, database, member);
        var slug = tenant.Access.Slug;

        Assert.Equal(HttpStatusCode.OK, await asManager.StatusAsync(Paths.Plan(slug)));
        Assert.Equal(HttpStatusCode.OK, await asManager.StatusAsync(Paths.Branding(slug)));
        Assert.Equal(HttpStatusCode.NotFound, await asManager.StatusAsync(Paths.ChoosePlan(slug, "team")));
        Assert.Equal(HttpStatusCode.NotFound, await asManager.StatusAsync(Paths.PretendPayment(slug, "team")));
        foreach (var path in new[] { Paths.Plan(slug), Paths.Branding(slug) })
        {
            Assert.Equal(HttpStatusCode.NotFound, await asMember.StatusAsync(path));
        }

        foreach (var path in new[]
        {
            Paths.Plan(theirs.Access.Slug), Paths.Branding(theirs.Access.Slug), Paths.PretendPayment(theirs.Access.Slug, "team"),
            Paths.VisitorData(theirs.Access.Slug, theirs.SiteId), Paths.VisitorData(slug, theirs.SiteId),
        })
        {
            Assert.Equal(HttpStatusCode.NotFound, await asManager.StatusAsync(path));
        }

        await asManager.PostAsync(Paths.PretendPayment(slug, "team"), "pay", new Dictionary<string, string>());
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from workspace_billing where workspace_id in ('{tenant.Access.WorkspaceId}', '{theirs.Access.WorkspaceId}')"));
    }

    [Fact]
    public async Task WithoutAProvider_NobodyPaysAndAnAdministratorAssigns()
    {
        var settings = _paid.Where(static entry => entry.Key != "Billing:Provider").ToDictionary();
        await using var host = new WebHost(database, settings);
        var tenant = await database.CreateTenantAsync();
        await database.ExecuteAsync($"update people set role = 3 where id = '{tenant.PersonId}'");
        var me = await TestPosts.SignInAsync(host, database, tenant);

        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.PretendPayment(tenant.Access.Slug, "team")));
        await me.PostAsync(Paths.AdministeredWorkspaces, $"plan-{tenant.Access.WorkspaceId}", new Dictionary<string, string> { ["Form.Plan"] = "team" });

        Assert.Contains("Your plan: Team", await me.ReadAsync(Paths.Plan(tenant.Access.Slug)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AClosedWorkspace_ShowsNoReportsButItsPlan()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        await database.GiveAsync(tenant, new() { WhenPastDue = PastDueRule.NoAccess, PastDueDays = 0 });
        await database.MissPaymentAsync(tenant, EventBuilder.Start);
        var me = await TestPosts.SignInAsync(host, database, tenant);
        var slug = tenant.Access.Slug;

        Assert.Equal(HttpStatusCode.Redirect, await me.StatusAsync(Paths.Overview(slug, tenant.SiteId)));
        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.ExportAll(slug, tenant.SiteId)));
        var page = await me.ReadAsync(Paths.Workspace(slug));
        Assert.Contains("Reports are closed", page, StringComparison.Ordinal);
        Assert.DoesNotContain("shop.example", page, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, await me.StatusAsync(Paths.Plan(slug)));
        Assert.Equal(HttpStatusCode.OK, await me.StatusAsync(Paths.WorkspaceSettings(slug)));
    }
}
