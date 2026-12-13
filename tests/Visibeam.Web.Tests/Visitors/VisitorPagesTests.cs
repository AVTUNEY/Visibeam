using System.Net;
using System.Text.Json;
using Visibeam.Domain.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Visitors;

[Trait("Category", "Docker")]
public sealed class VisitorPagesTests(TestDatabase database)
{
    private const string Ada = "ada@example.test";

    [Fact]
    public async Task Visitor_IsFoundExportedAndErasedWithoutTheIdInAnAddress()
    {
        await using var host = new WebHost(database);
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0, Guid.NewGuid(), distinctId: Ada), site.Events.View(1, Guid.NewGuid(), distinctId: "bob"));
        var tenant = site.Tenant;
        var me = await TestPosts.SignInAsync(host, database, tenant);
        var page = Paths.VisitorData(tenant.Access.Slug, tenant.SiteId);
        var form = new Dictionary<string, string> { ["Form.Visitor"] = Ada };

        Assert.Contains("What is stored", (await me.PostAsync(page, "find", form)).Page, StringComparison.Ordinal);
        Assert.Contains("Nothing is stored", (await me.PostAsync(page, "find", new Dictionary<string, string> { ["Form.Visitor"] = "eve" })).Page, StringComparison.Ordinal);
        var (status, file, _) = await me.PostAsync(Paths.ExportVisitor(tenant.Access.Slug, tenant.SiteId), "", new Dictionary<string, string> { ["visitor"] = Ada });
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(Ada, JsonDocument.Parse(file).RootElement.GetProperty("visitor").GetString());

        var erased = await me.PostAsync(page, "erase-visitor", form);
        Assert.Contains("Erased: 1 sessions", erased.Page, StringComparison.Ordinal);
        Assert.Equal("bob", await database.ScalarAsync<string>($"select string_agg(distinct_id, ',') from sessions where site_id = '{tenant.SiteId}'"));
    }

    [Fact]
    public async Task Visitors_AreClosedToViewersAndOtherWorkspaces()
    {
        await using var host = new WebHost(database);
        var (mine, theirs) = (await TestSite.CreateAsync(database), await TestSite.CreateAsync(database));
        await mine.StoreAsync(mine.Events.View(0, Guid.NewGuid(), distinctId: Ada));
        await theirs.StoreAsync(theirs.Events.View(0, Guid.NewGuid(), distinctId: Ada));
        var viewer = mine.Tenant with { PersonId = await database.AddPersonAsync() };
        await database.JoinAsync(mine.Tenant, viewer.PersonId, WorkspaceRole.Viewer);
        var asViewer = await TestPosts.SignInAsync(host, database, viewer);
        var asOwner = await TestPosts.SignInAsync(host, database, mine.Tenant);
        var fields = new Dictionary<string, string> { ["visitor"] = Ada, ["Form.Visitor"] = Ada };

        foreach (var (person, tenant, slug) in new[]
        {
            (asViewer, mine.Tenant, mine.Tenant.Access.Slug), (asOwner, theirs.Tenant, mine.Tenant.Access.Slug), (asOwner, theirs.Tenant, theirs.Tenant.Access.Slug),
        })
        {
            Assert.Equal(HttpStatusCode.NotFound, await person.StatusAsync(Paths.VisitorData(slug, tenant.SiteId)));
            Assert.Equal(HttpStatusCode.NotFound, (await person.PostAsync(Paths.ExportVisitor(slug, tenant.SiteId), "", fields)).Status);
            await person.PostAsync(Paths.VisitorData(slug, tenant.SiteId), "erase-visitor", fields);
        }

        Assert.Equal(2L, await database.ScalarAsync<long>($"select count(*) from sessions where site_id in ('{mine.Tenant.SiteId}', '{theirs.Tenant.SiteId}')"));
    }
}
