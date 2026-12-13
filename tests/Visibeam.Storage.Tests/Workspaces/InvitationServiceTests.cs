using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Workspaces;

public sealed class InvitationServiceTests(TestDatabase database)
{
    private readonly FakeTimeProvider _clock = new(EventBuilder.Start);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private InvitationService Invitations => new(database.Web, database.Sessions, _clock);

    [Fact]
    public async Task Invitation_GivesExactlyItsRoleInItsWorkspace()
    {
        var tenant = await database.CreateTenantAsync("Acme");
        var other = await database.CreateTenantAsync();
        var person = await database.AddPersonAsync("Ada");
        var (code, _) = await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Viewer, InvitationLifetime.Week, Token);

        Assert.Equal(new("Acme", WorkspaceRole.Viewer), await Invitations.FindAsync(code!, Token));
        var change = await Invitations.AcceptAsync(person, $" {code!.ToLowerInvariant()} ", Token);

        Assert.Equal(new(tenant.Access.Slug, WorkspaceProblem.None), change);
        var access = Assert.Single(await database.Workspaces.ForPersonAsync(person, Token));
        Assert.Equal((tenant.Access.WorkspaceId, WorkspaceRole.Viewer), (access.WorkspaceId, access.Role));
        Assert.Null(await database.Workspaces.FindAsync(person, other.Access.Slug, Token));
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from invitations where encode(code_hash, 'escape') like '%{code}%'"));
    }

    [Fact]
    public async Task Invitation_DoesNotChangeTheRoleOfAMember()
    {
        var tenant = await database.CreateTenantAsync();
        var viewer = await database.JoinAsync(tenant, WorkspaceRole.Viewer);
        var (code, _) = await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Manager, InvitationLifetime.Unlimited, Token);

        Assert.Equal(WorkspaceProblem.AlreadyMember, (await Invitations.AcceptAsync(viewer.PersonId!.Value, code!, Token)).Problem);
        Assert.Equal(WorkspaceRole.Viewer, (await database.Workspaces.FindAsync(viewer.PersonId.Value, tenant.Access.Slug, Token))!.Role);
    }

    [Fact]
    public async Task Invitation_EndsWithItsTimeItsRevocationAndItsAuthor()
    {
        var tenant = await database.CreateTenantAsync();
        var manager = await database.JoinAsync(tenant, WorkspaceRole.Manager);
        var person = await database.AddPersonAsync();
        var brief = (await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Member, InvitationLifetime.Day, Token)).Code!;
        var lasting = (await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Member, InvitationLifetime.Unlimited, Token)).Code!;
        var theirs = (await Invitations.CreateAsync(manager, WorkspaceRole.Manager, InvitationLifetime.Unlimited, Token)).Code!;

        _clock.Advance(TimeSpan.FromDays(1));
        var rows = await Invitations.ListAsync(tenant.Access, Token);
        Assert.Equal(2, rows.Count);
        Assert.Equal(WorkspaceProblem.None, await Invitations.RevokeAsync(tenant.Access, rows.Single(static row => row.Role == WorkspaceRole.Member).Id, Token));
        await new MemberService(database.Sessions, _clock).RemoveAsync(tenant.Access, manager.PersonId!.Value, Token);

        foreach (var code in new[] { brief, lasting, theirs, "", "AAAAAAAAAAAA" })
        {
            Assert.Null(await Invitations.FindAsync(code, Token));
            Assert.Equal(WorkspaceProblem.InvitationNotValid, (await Invitations.AcceptAsync(person, code, Token)).Problem);
        }

        Assert.Equal(WorkspaceProblem.InvitationNotValid, (await Invitations.AcceptAsync(manager.PersonId.Value, theirs, Token)).Problem);
        Assert.Empty(await database.Workspaces.ForPersonAsync(person, Token));
        Assert.Empty(await Invitations.ListAsync(tenant.Access, Token));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Invitation_DoesNotBringBackSomebodyWhoWasRemovedOrLeft(bool leaves)
    {
        var tenant = await database.CreateTenantAsync();
        var person = await database.AddPersonAsync();
        var used = (await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Manager, InvitationLifetime.Unlimited, Token)).Code!;
        var unused = (await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Manager, InvitationLifetime.Unlimited, Token)).Code!;
        await Invitations.AcceptAsync(person, used, Token);
        var members = new MemberService(database.Sessions, _clock);
        await members.ChangeRoleAsync(tenant.Access, person, WorkspaceRole.Viewer, Token);
        var access = (await database.Workspaces.FindAsync(person, tenant.Access.Slug, Token))!;

        Assert.Equal(WorkspaceProblem.None, leaves ? await members.LeaveAsync(access, Token) : await members.RemoveAsync(tenant.Access, person, Token));

        Assert.Equal(WorkspaceProblem.InvitationNotValid, (await Invitations.AcceptAsync(person, used, Token)).Problem);
        Assert.Equal(WorkspaceProblem.InvitationNotValid, (await Invitations.AcceptAsync(person, unused, Token)).Problem);
        Assert.Equal(WorkspaceProblem.None, (await Invitations.AcceptAsync(await database.AddPersonAsync(), used, Token)).Problem);
        var renewed = (await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Viewer, InvitationLifetime.Week, Token)).Code!;
        Assert.Equal(WorkspaceProblem.None, (await Invitations.AcceptAsync(person, renewed, Token)).Problem);
    }

    [Fact]
    public async Task Invitations_NeedAManagerAndNeverMakeOwners()
    {
        var tenant = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Member, InvitationLifetime.Week, Token);
        var id = Assert.Single(await Invitations.ListAsync(tenant.Access, Token)).Id;

        foreach (var role in new[] { WorkspaceRole.Viewer, WorkspaceRole.Member })
        {
            var access = await database.JoinAsync(tenant, role);
            Assert.Equal(WorkspaceProblem.NotAllowed, (await Invitations.CreateAsync(access, WorkspaceRole.Viewer, InvitationLifetime.Week, Token)).Problem);
            Assert.Equal(WorkspaceProblem.NotAllowed, await Invitations.RevokeAsync(access, id, Token));
            Assert.Empty(await Invitations.ListAsync(access, Token));
        }

        Assert.Equal(WorkspaceProblem.NotAllowed, (await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Owner, InvitationLifetime.Week, Token)).Problem);
        Assert.Equal(WorkspaceProblem.NotAllowed, (await Invitations.CreateAsync(tenant.Access, (WorkspaceRole)7, InvitationLifetime.Week, Token)).Problem);
        Assert.Equal(WorkspaceProblem.NotFound, await Invitations.RevokeAsync(theirs.Access, id, Token));
        Assert.Empty(await Invitations.ListAsync(theirs.Access, Token));
    }
}
