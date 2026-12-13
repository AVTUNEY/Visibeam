using System.Net;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Administration;

[Trait("Category", "Docker")]
public sealed class AdministrationPagesTests(TestDatabase database)
{
    private static readonly string[] _pages =
        [Paths.Administration, Paths.AdministeredWorkspaces, Paths.AdministeredSites, Paths.InstallationSettings, Paths.InstallationLog, Paths.InstallationLogExport, Paths.Operations];

    [Fact]
    public async Task Pages_DoNotExistForOtherPeople()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var me = await TestPosts.SignInAsync(host, database, tenant);

        foreach (var page in _pages)
        {
            Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(page));
            using var response = await host.CreateVisitor().GetAsync(page, CancellationToken.None);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        Assert.DoesNotContain(Paths.Administration, await me.ReadAsync(Paths.Account), StringComparison.Ordinal);
        foreach (var (path, handler) in new[]
        {
            (Paths.Administration, "add-person"), (Paths.Administration, $"role-{tenant.PersonId}"), (Paths.Administration, $"link-{tenant.PersonId}"),
            (Paths.AdministeredWorkspaces, $"delete-{tenant.Access.WorkspaceId}"), (Paths.InstallationSettings, "installation"),
        })
        {
            var (status, _, _) = await me.PostAsync(
                path, handler, new Dictionary<string, string> { ["Form.Role"] = "Administrator", ["Form.Name"] = "Tenant", ["Form.Email"] = "eve@example.test" });
            Assert.True(status is HttpStatusCode.BadRequest or HttpStatusCode.NotFound, $"{path} {handler}: {status}");
        }

        Assert.Equal(2, await database.ScalarAsync<short>($"select role from people where id = '{tenant.PersonId}'"));
        Assert.Equal(0L, await database.ScalarAsync<long>("select count(*) from people where email = 'eve@example.test'"));
        Assert.True(await database.ScalarAsync<bool>("select password_sign_in from installation"));
    }

    [Fact]
    public async Task Administrators_SeeNamesButNoReports()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync("Mine");
        var theirs = await database.CreateTenantAsync($"Their-{Guid.NewGuid():N}");
        await database.ExecuteAsync($"update people set role = 3 where id = '{mine.PersonId}'");
        var me = await TestPosts.SignInAsync(host, database, mine);

        foreach (var page in _pages)
        {
            Assert.Equal(HttpStatusCode.OK, await me.StatusAsync(page));
        }

        Assert.Contains("Their-", await me.ReadAsync(Paths.AdministeredWorkspaces), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.Workspace(theirs.Access.Slug)));
        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.Overview(theirs.Access.Slug, theirs.SiteId)));
        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.WorkspaceSettings(theirs.Access.Slug)));
        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.ExportAll(theirs.Access.Slug, theirs.SiteId)));
        Assert.Contains("The audit log keeps the name", await me.ReadAsync(Paths.Administration), StringComparison.Ordinal);
    }
}
