using System.Net;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Auditing;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Workspaces;

[Trait("Category", "Docker")]
public sealed class WorkspacePagesTests(TestDatabase database)
{
    private static readonly Dictionary<string, string> _nothing = [];

    [Fact]
    public async Task Pages_OfAnotherWorkspaceLookLikeTheyDoNotExist()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync("Mine");
        var theirs = await database.CreateTenantAsync("Theirs");
        var me = await TestPosts.SignInAsync(host, database, mine);

        Assert.Equal(HttpStatusCode.OK, await me.StatusAsync(Paths.WorkspaceSettings(mine.Access.Slug)));
        Assert.Equal(HttpStatusCode.OK, await me.StatusAsync(Paths.WorkspaceLog(mine.Access.Slug)));
        foreach (var path in new[]
        {
            Paths.WorkspaceSettings(theirs.Access.Slug), Paths.WorkspaceLog(theirs.Access.Slug), Paths.WorkspaceLogExport(theirs.Access.Slug),
        })
        {
            Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(path));
        }

        foreach (var handler in new[] { "rename", "invite", "leave-workspace", "delete-workspace", $"remove-{theirs.PersonId}", $"role-{theirs.PersonId}" })
        {
            var (status, _, _) = await me.PostAsync(
                Paths.WorkspaceSettings(theirs.Access.Slug), handler, new Dictionary<string, string> { ["Form.Name"] = "Theirs", ["Form.Role"] = "Owner" });
            Assert.NotEqual(HttpStatusCode.OK, status);
            Assert.NotEqual(HttpStatusCode.Found, status);
        }

        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from workspaces where name = 'Theirs' and deleted_at is null and id = '{theirs.Access.WorkspaceId}'"));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from memberships where workspace_id = '{theirs.Access.WorkspaceId}'"));
    }

    [Theory]
    [InlineData(WorkspaceRole.Viewer)]
    [InlineData(WorkspaceRole.Member)]
    public async Task PeopleWithoutTheRight_CannotRaiseThemselvesByAnyRequest(WorkspaceRole role)
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync("Acme");
        await database.JoinAsync(tenant, WorkspaceRole.Owner);
        await database.ExecuteAsync($"update memberships set role = {(int)role} where person_id = '{tenant.PersonId}'");
        var me = await TestPosts.SignInAsync(host, database, tenant);
        var settings = Paths.WorkspaceSettings(tenant.Access.Slug);

        foreach (var wanted in new[] { "Manager", "Owner", "4", "99" })
        {
            foreach (var handler in new[] { $"role-{tenant.PersonId}", "invite", "rename", "delete-workspace" })
            {
                var answer = await me.PostAsync(settings, handler, new Dictionary<string, string> { ["Form.Role"] = wanted, ["Form.Name"] = "Acme", ["Form.Lifetime"] = "Unlimited" });
                Assert.Equal(HttpStatusCode.BadRequest, answer.Status);
            }
        }

        Assert.Equal((short)role, await RoleAsync(tenant));
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from invitations where workspace_id = '{tenant.Access.WorkspaceId}'"));
        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.WorkspaceLog(tenant.Access.Slug)));
        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.WorkspaceLogExport(tenant.Access.Slug)));
        Assert.DoesNotContain("@example.test", await me.ReadAsync(settings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Managers_CannotPostTheRoleOfAnOwner()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var owner = await database.JoinAsync(tenant, WorkspaceRole.Owner);
        await database.ExecuteAsync($"update memberships set role = 3 where person_id = '{tenant.PersonId}'");
        var me = await TestPosts.SignInAsync(host, database, tenant);
        var settings = Paths.WorkspaceSettings(tenant.Access.Slug);
        var ownerRole = new Dictionary<string, string> { ["Form.Role"] = "Owner" };

        var (status, page, _) = await me.PostAsync(settings, $"role-{tenant.PersonId}", ownerRole);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Your role does not allow this.", page, StringComparison.Ordinal);
        Assert.Equal(3, await RoleAsync(tenant));
        Assert.Contains("Your role does not allow this.", (await me.PostAsync(settings, "invite", ownerRole)).Page, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await me.PostAsync(settings, $"role-{owner.PersonId}", new Dictionary<string, string> { ["Form.Role"] = "Viewer" })).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await me.PostAsync(settings, $"remove-{owner.PersonId}", _nothing)).Status);
    }

    [Fact]
    public async Task Invitation_IsShownOnceAndJoinsWithItsRole()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync("Acme");
        var guest = await database.CreateTenantAsync("Guest");
        var me = await TestPosts.SignInAsync(host, database, tenant);
        var them = await TestPosts.SignInAsync(host, database, guest);
        var settings = Paths.WorkspaceSettings(tenant.Access.Slug);

        var (_, page, _) = await me.PostAsync(settings, "invite", new Dictionary<string, string> { ["Form.Role"] = "Viewer", ["Form.Lifetime"] = "Day" });
        var code = System.Text.RegularExpressions.Regex.Match(page, "id=\"invitation-code\"[^>]*>([A-Z0-9]{12})<").Groups[1].Value;
        Assert.Equal(12, code.Length);
        Assert.DoesNotContain(code, await me.ReadAsync(settings), StringComparison.Ordinal);

        var offer = await them.ReadAsync(Paths.JoinWith(code));
        Assert.Contains("You are invited to Acme. Your role: View only.", offer, StringComparison.Ordinal);
        var (status, _, location) = await them.PostAsync(Paths.JoinWith(code), "accept", new Dictionary<string, string> { ["Form.Code"] = code, ["Form.Role"] = "Owner" });
        Assert.Equal(HttpStatusCode.Found, status);
        Assert.EndsWith(Paths.Workspace(tenant.Access.Slug), location, StringComparison.Ordinal);
        Assert.Equal(1, await database.ScalarAsync<short>($"select role from memberships where person_id = '{guest.PersonId}' and workspace_id = '{tenant.Access.WorkspaceId}'"));
        Assert.Contains("This invitation is not valid", await them.ReadAsync(Paths.JoinWith("AAAAAAAAAAAA")), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, await them.StatusAsync(Paths.Settings(tenant.Access.Slug, tenant.SiteId)));
    }

    [Fact]
    public async Task Log_FiltersAndDisarmsFormulas()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync("Acme");
        var me = await TestPosts.SignInAsync(host, database, tenant);
        var log = new AuditLog(database.Sessions, TimeProvider.System);
        await log.RecordAsync(tenant.Access, new(AuditAction.SiteChanged, "=cmd|' /C calc'!A0", "<b>old</b>", "new"), CancellationToken.None);
        await log.RecordAsync(tenant.Access, new(AuditAction.DataExported, "Shop", null, "pages"), CancellationToken.None);

        var all = await me.ReadAsync(Paths.WorkspaceLogExport(tenant.Access.Slug));
        var one = await me.ReadAsync($"{Paths.WorkspaceLogExport(tenant.Access.Slug)}?action=DataExported");
        var page = await me.ReadAsync($"{Paths.WorkspaceLog(tenant.Access.Slug)}?action=SiteChanged&person=tes");

        Assert.Contains("\"'=cmd|' /C calc'!A0\",\"Test\",\"'<b>old</b>", all.Replace("\"<b>", "\"'<b>", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.Equal(3, all.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.Equal(2, one.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.DoesNotContain("<b>old</b>", page, StringComparison.Ordinal);
        Assert.DoesNotContain("Exported data</th>", page, StringComparison.Ordinal);
        Assert.Contains("&lt;b&gt;old", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Exports_AreRecorded()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var me = await TestPosts.SignInAsync(host, database, tenant);

        await me.ReadAsync(Paths.ExportAll(tenant.Access.Slug, tenant.SiteId));

        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from audit_entries where workspace_id = '{tenant.Access.WorkspaceId}' and action = 80 and subject = 'Shop' and later = 'lists'"));
    }

    private Task<short> RoleAsync(TestTenant tenant) =>
        database.ScalarAsync<short>($"select role from memberships where person_id = '{tenant.PersonId}' and workspace_id = '{tenant.Access.WorkspaceId}'");
}
