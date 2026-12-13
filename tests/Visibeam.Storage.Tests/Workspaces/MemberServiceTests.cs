using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Workspaces;

public sealed class MemberServiceTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private MemberService Members => new(database.Sessions, TimeProvider.System);

    [Theory]
    [InlineData(WorkspaceRole.Viewer)]
    [InlineData(WorkspaceRole.Member)]
    public async Task PeopleWithoutTheRight_ChangeNobody(WorkspaceRole role)
    {
        var tenant = await database.CreateTenantAsync();
        var actor = await database.JoinAsync(tenant, role);
        var other = await database.JoinAsync(tenant, WorkspaceRole.Viewer);

        Assert.Equal(WorkspaceProblem.NotAllowed, await Members.ChangeRoleAsync(actor, actor.PersonId!.Value, WorkspaceRole.Manager, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await Members.ChangeRoleAsync(actor, other.PersonId!.Value, WorkspaceRole.Member, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await Members.RemoveAsync(actor, tenant.PersonId, Token));
        Assert.Equal(role, await RoleAsync(actor));
        Assert.All(await Members.ListAsync(actor, Token), static member => Assert.Null(member.Email));
    }

    [Fact]
    public async Task Managers_CannotMakeThemselvesOwnersOrTouchOwners()
    {
        var tenant = await database.CreateTenantAsync();
        var manager = await database.JoinAsync(tenant, WorkspaceRole.Manager);
        await database.JoinAsync(tenant, WorkspaceRole.Owner);
        var viewer = await database.JoinAsync(tenant, WorkspaceRole.Viewer);

        Assert.Equal(WorkspaceProblem.NotAllowed, await Members.ChangeRoleAsync(manager, manager.PersonId!.Value, WorkspaceRole.Owner, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await Members.ChangeRoleAsync(manager, tenant.PersonId, WorkspaceRole.Viewer, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await Members.RemoveAsync(manager, tenant.PersonId, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await Members.ChangeRoleAsync(manager, viewer.PersonId!.Value, (WorkspaceRole)9, Token));
        Assert.Equal(WorkspaceProblem.None, await Members.ChangeRoleAsync(manager, viewer.PersonId.Value, WorkspaceRole.Manager, Token));
        Assert.Equal(WorkspaceRole.Manager, await RoleAsync(viewer));
        Assert.Contains(await Members.ListAsync(manager, Token), static member => member.Email is not null);
    }

    [Fact]
    public async Task LastOwner_CannotLeaveBeDemotedOrBeRemoved()
    {
        var tenant = await database.CreateTenantAsync();
        var locked = await database.AddPersonAsync();
        await database.JoinAsync(tenant, locked, WorkspaceRole.Owner);
        await database.ExecuteAsync($"update people set disabled_at = now() where id = '{locked}'");
        await database.JoinAsync(tenant, await database.AddPersonAsync(role: InstallationRole.ViewOnly), WorkspaceRole.Owner);

        Assert.Equal(WorkspaceProblem.LastOwner, await Members.LeaveAsync(tenant.Access, Token));
        Assert.Equal(WorkspaceProblem.LastOwner, await Members.ChangeRoleAsync(tenant.Access, tenant.PersonId, WorkspaceRole.Manager, Token));
        Assert.Equal(WorkspaceProblem.LastOwner, await Members.RemoveAsync(tenant.Access, tenant.PersonId, Token));

        await database.JoinAsync(tenant, WorkspaceRole.Owner);
        Assert.Equal(WorkspaceProblem.None, await Members.LeaveAsync(tenant.Access, Token));
        Assert.Null(await database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, Token));
    }

    [Fact]
    public async Task TwoOwnersLeavingAtOnce_LeaveOneBehind()
    {
        var tenant = await database.CreateTenantAsync();
        var second = await database.JoinAsync(tenant, WorkspaceRole.Owner);

        var answers = await Task.WhenAll(Members.LeaveAsync(tenant.Access, Token), Members.LeaveAsync(second, Token));

        Assert.Equal([WorkspaceProblem.None, WorkspaceProblem.LastOwner], answers.Order());
    }

    [Fact]
    public async Task AnAccess_IsWorthNothingOnceTheRoleIsGone()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0));
        var manager = await database.JoinAsync(site.Tenant, WorkspaceRole.Manager);
        var viewer = await database.JoinAsync(site.Tenant, WorkspaceRole.Viewer);
        Assert.Single(await database.Sites.ListAsync(manager, Token));

        await Members.ChangeRoleAsync(site.Tenant.Access, manager.PersonId!.Value, WorkspaceRole.Member, Token);
        await Members.RemoveAsync(site.Tenant.Access, viewer.PersonId!.Value, Token);

        var workspaces = new WorkspaceService(database.Web, database.Sessions, new(), TimeProvider.System);
        foreach (var ended in new[] { manager, viewer })
        {
            await RefusedAsync(database.Sites.ListAsync(ended, Token));
            await RefusedAsync(Members.ListAsync(ended, Token));
            await RefusedAsync(Members.ChangeRoleAsync(ended, ended.PersonId!.Value, WorkspaceRole.Manager, Token));
            await RefusedAsync(workspaces.RenameAsync(ended, "Mine now", Token));
            await RefusedAsync(workspaces.DeleteAsync(ended, "Tenant", Token));
        }

        Assert.Single(await database.Sites.ListAsync((await database.Workspaces.FindAsync(manager.PersonId.Value, manager.Slug, Token))!, Token));
    }

    [Fact]
    public async Task ViewOnlyPeople_StayViewOnlyEverywhere()
    {
        var tenant = await database.CreateTenantAsync();
        var person = await database.AddPersonAsync(role: InstallationRole.ViewOnly);
        var access = await database.JoinAsync(tenant, person, WorkspaceRole.Owner);
        var claimed = new WorkspaceAccess(access.WorkspaceId, access.Name, access.Slug, WorkspaceRole.Owner, person);

        Assert.Equal(WorkspaceRole.Viewer, access.Role);
        Assert.Single(await database.Sites.ListAsync(access, Token));
        await RefusedAsync(database.Sites.ListAsync(claimed, Token));
        await RefusedAsync(Members.RemoveAsync(claimed, tenant.PersonId, Token));
        Assert.Equal(
            WorkspaceProblem.NotAllowed,
            (await new WorkspaceService(database.Web, database.Sessions, new(), TimeProvider.System).CreateAsync(person, "Own", Token)).Problem);
    }

    [Fact]
    public async Task DisabledPeople_GetNoMailFromTheWorkspace()
    {
        var tenant = await database.CreateTenantAsync();
        var member = await database.JoinAsync(tenant, WorkspaceRole.Member);
        var recipients = new SignalMembers(database.Sessions);
        Assert.Equal(2, (await recipients.ListAsync(tenant.Access, Token)).Count);

        await database.ExecuteAsync($"update people set disabled_at = now() where id = '{member.PersonId}'");

        Assert.Equal(tenant.PersonId, Assert.Single(await recipients.ListAsync(tenant.Access, Token)).PersonId);
    }

    [Fact]
    public async Task People_OfAnotherWorkspaceAreNotFound()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();

        Assert.Equal(WorkspaceProblem.NotFound, await Members.ChangeRoleAsync(mine.Access, theirs.PersonId, WorkspaceRole.Viewer, Token));
        Assert.Equal(WorkspaceProblem.NotFound, await Members.RemoveAsync(mine.Access, theirs.PersonId, Token));
        Assert.Equal(mine.PersonId, Assert.Single(await Members.ListAsync(mine.Access, Token)).PersonId);
        Assert.Equal(WorkspaceRole.Owner, await RoleAsync(theirs.Access));
    }

    private static Task<AccessChangedException> RefusedAsync(Task work) => Assert.ThrowsAsync<AccessChangedException>(() => work);

    private async Task<WorkspaceRole> RoleAsync(WorkspaceAccess access) =>
        (WorkspaceRole)await database.ScalarAsync<short>($"select role from memberships where person_id = '{access.PersonId}' and workspace_id = '{access.WorkspaceId}'");
}
