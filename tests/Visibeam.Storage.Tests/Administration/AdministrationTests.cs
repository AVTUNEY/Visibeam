using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Administration;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Administration;

public sealed class AdministrationTests(AdministrationTests.OwnDatabase own) : IClassFixture<AdministrationTests.OwnDatabase>
{
    private const string Password = "a password for tests";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private TestDatabase Database => own.Database;

    private PeopleAdministration People => new(Database.Web, Database.Sessions, TimeProvider.System);

    private WorkspaceAdministration Workspaces => new(Database.Web, Database.Sessions, new(), TimeProvider.System);

    private InstallationService Installation => new(Database.Web, TimeProvider.System);

    [Theory]
    [InlineData(InstallationRole.ViewOnly, false)]
    [InlineData(InstallationRole.Standard, false)]
    [InlineData(InstallationRole.Administrator, true)]
    public async Task EveryMethod_RefusesPeopleWhoAreNotAdministrators(InstallationRole role, bool isDisabled)
    {
        var tenant = await Database.CreateTenantAsync("Acme");
        var actor = await Database.AddPersonAsync(role: role);
        await Database.JoinAsync(tenant, actor, WorkspaceRole.Owner);
        await Database.ExecuteAsync($"update people set disabled_at = {(isDisabled ? "now()" : "null")} where id = '{actor}'");
        var settings = await Installation.ReadAsync(Token);

        Assert.Null(await People.ListAsync(actor, Token));
        Assert.Equal(AdministrationProblem.NotAllowed, (await People.CreateAsync(actor, "Eve", "eve@example.test", InstallationRole.Administrator, Token)).Problem);
        Assert.Equal(new(null, AdministrationProblem.NotAllowed), await People.CreatePasswordLinkAsync(actor, tenant.PersonId, Token));
        Assert.Equal(AdministrationProblem.NotAllowed, await People.ChangeRoleAsync(actor, actor, InstallationRole.Administrator, Token));
        Assert.Equal(AdministrationProblem.NotAllowed, await People.DisableAsync(actor, tenant.PersonId, Token));
        Assert.Equal(AdministrationProblem.NotAllowed, await People.EnableAsync(actor, actor, Token));
        Assert.Equal(AdministrationProblem.NotAllowed, await People.DeleteAsync(actor, tenant.PersonId, tenant.Access.Slug, Token));
        Assert.Empty(await Workspaces.ListAsync(actor, Token));
        Assert.Empty(await Workspaces.SitesAsync(actor, Token));
        Assert.Null(await Workspaces.AuditAsync(actor, AuditFilter.None, 10, Token));
        Assert.Equal(AdministrationProblem.NotAllowed, await Workspaces.DeleteAsync(actor, tenant.Access.WorkspaceId, "Acme", Token));
        Assert.Equal(AdministrationProblem.NotAllowed, await Installation.SaveAsync(actor, new(false, WorkspaceCreation.Administrators, false), Token));
        Assert.Equal(settings, await Installation.ReadAsync(Token));
        Assert.NotNull(await Database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, Token));
    }

    [Fact]
    public async Task Workspaces_KeepAnOwnerWhoCanAct()
    {
        var administrator = await Database.AddPersonAsync("Root", InstallationRole.Administrator);
        var tenant = await Database.CreateTenantAsync("Orphanage");
        Assert.Equal(AdministrationProblem.None, await People.DisableAsync(administrator, tenant.PersonId, Token));
        Assert.Equal(AdministrationProblem.None, await People.EnableAsync(administrator, tenant.PersonId, Token));
        var member = await Database.AddPersonAsync("Ada");
        await Database.ExecuteAsync($"update people set email = 'ada-{member:N}@example.test' where id = '{member}'");
        await Database.JoinAsync(tenant, member, WorkspaceRole.Viewer);

        Assert.Equal(AdministrationProblem.OwnsWorkspaces, await People.DisableAsync(administrator, tenant.PersonId, Token));
        Assert.Equal(AdministrationProblem.OwnsWorkspaces, await People.ChangeRoleAsync(administrator, tenant.PersonId, InstallationRole.ViewOnly, Token));
        Assert.Equal(AdministrationProblem.NotMember, await Workspaces.AppointOwnerAsync(administrator, tenant.Access.WorkspaceId, "stranger@example.test", Token));
        Assert.Equal(AdministrationProblem.NotAllowed, await Workspaces.AppointOwnerAsync(member, tenant.Access.WorkspaceId, $"ada-{member:N}@example.test", Token));
        Assert.Equal(AdministrationProblem.None, await Workspaces.AppointOwnerAsync(administrator, tenant.Access.WorkspaceId, $"ADA-{member:N}@example.test", Token));
        Assert.Equal(AdministrationProblem.None, await People.DisableAsync(administrator, tenant.PersonId, Token));
        Assert.Equal(WorkspaceRole.Owner, (await Database.Workspaces.FindAsync(member, tenant.Access.Slug, Token))!.Role);
    }

    [Fact]
    public async Task PasswordLink_IsWrittenIntoTheLogOfThePersonsWorkspaces()
    {
        var administrator = await Database.AddPersonAsync("Root", InstallationRole.Administrator);
        var tenant = await Database.CreateTenantAsync();

        await People.CreatePasswordLinkAsync(administrator, tenant.PersonId, Token);

        Assert.Equal(1L, await Database.ScalarAsync<long>(
            $"select count(*) from audit_entries where workspace_id = '{tenant.Access.WorkspaceId}' and person_id = '{administrator}' and action = {(short)AuditAction.PasswordLinkCreated}"));
        Assert.NotNull(await Database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, Token));
    }

    [Fact]
    public async Task People_AreCreatedWithALinkInsteadOfAPassword()
    {
        var administrator = await Database.AddPersonAsync("Root", InstallationRole.Administrator);
        var (token, _) = await People.CreateAsync(administrator, "Ada", "Ada@Example.test", InstallationRole.Standard, Token);
        var signIn = new SignInService(Database.Web, TimeProvider.System);

        Assert.Equal(AdministrationProblem.EmailTaken, (await People.CreateAsync(administrator, "Ada", "ada@example.test", InstallationRole.Standard, Token)).Problem);
        Assert.Equal(AdministrationProblem.InvalidEmail, (await People.CreateAsync(administrator, "Ada", "ada", InstallationRole.Standard, Token)).Problem);
        Assert.Null(await signIn.SignInAsync("ada@example.test", "", Token));
        Assert.Equal(PasswordLinkProblem.None, await new PasswordLinks(Database.Web, TimeProvider.System).UseAsync(token!, Password, Token));
        var session = (await signIn.SignInAsync("ada@example.test", Password, Token))!;
        var ada = (await signIn.FindPersonAsync(session, Token))!;
        Assert.Equal(InstallationRole.Standard, ada.Role);

        Assert.Equal(AdministrationProblem.None, await People.DisableAsync(administrator, ada.Id, Token));
        Assert.Null(await signIn.FindPersonAsync(session, Token));
        Assert.Null(await signIn.SignInAsync("ada@example.test", Password, Token));
        Assert.Equal(AdministrationProblem.None, await People.EnableAsync(administrator, ada.Id, Token));
        Assert.NotNull(await signIn.SignInAsync("ada@example.test", Password, Token));
        Assert.Contains((await People.ListAsync(administrator, Token))!, person => person.Id == ada.Id && person.LastSeenAt is not null && !person.IsDisabled);

        Assert.Equal(AdministrationProblem.NameDoesNotMatch, await People.DeleteAsync(administrator, ada.Id, "other@example.test", Token));
        Assert.Equal(AdministrationProblem.None, await People.DeleteAsync(administrator, ada.Id, "ada@example.test", Token));
        Assert.Equal(AdministrationProblem.NotFound, await People.DisableAsync(administrator, ada.Id, Token));
        Assert.Contains((await Workspaces.AuditAsync(administrator, AuditFilter.None, 50, Token))!, static row => row is { Person: "Root", Fact: { Action: AuditAction.PersonDeleted, Subject: "Ada" } });
    }

    [Fact]
    public async Task Administrators_CannotLockEverybodyOut()
    {
        var administrator = await Database.AddPersonAsync(role: InstallationRole.Administrator);
        var tenant = await Database.CreateTenantAsync();
        await Database.ExecuteAsync($"update people set role = 2 where role = 3 and id <> '{administrator}'");

        Assert.Equal(AdministrationProblem.LastAdministrator, await People.ChangeRoleAsync(administrator, administrator, InstallationRole.Standard, Token));
        Assert.Equal(AdministrationProblem.OwnAccount, await People.DisableAsync(administrator, administrator, Token));
        Assert.Equal(AdministrationProblem.OwnAccount, await People.DeleteAsync(administrator, administrator, $"{administrator:N}@example.test", Token));
        Assert.Equal(AdministrationProblem.NotAllowed, await People.ChangeRoleAsync(administrator, tenant.PersonId, (InstallationRole)7, Token));
        await Database.ExecuteAsync($"update people set email = 'sole-owner@example.test' where id = '{tenant.PersonId}'");
        Assert.Equal(AdministrationProblem.OwnsWorkspaces, await People.DeleteAsync(administrator, tenant.PersonId, "sole-owner@example.test", Token));
    }

    [Fact]
    public async Task Administrators_SeeWorkspacesButNotTheirReports()
    {
        var administrator = await Database.AddPersonAsync(role: InstallationRole.Administrator);
        var tenant = await Database.CreateTenantAsync("Walked");
        await Database.JoinAsync(tenant, WorkspaceRole.Viewer);

        var row = Assert.Single(await Workspaces.ListAsync(administrator, Token), item => item.Id == tenant.Access.WorkspaceId);
        Assert.Equal(("Walked", 2, 1), (row.Name, row.Members, row.Sites));
        Assert.Equal(["Test"], row.Owners);
        Assert.Contains(await Workspaces.SitesAsync(administrator, Token), site => site.Id == tenant.SiteId && site.Workspace == "Walked");
        Assert.Null(await Database.Workspaces.FindAsync(administrator, tenant.Access.Slug, Token));

        Assert.Equal(AdministrationProblem.NameDoesNotMatch, await Workspaces.DeleteAsync(administrator, tenant.Access.WorkspaceId, "x", Token));
        Assert.Equal(AdministrationProblem.None, await Workspaces.DeleteAsync(administrator, tenant.Access.WorkspaceId, "Walked", Token));
        Assert.Empty(await Database.Workspaces.ForPersonAsync(tenant.PersonId, Token));
        Assert.DoesNotContain(await Workspaces.ListAsync(administrator, Token), item => item.Id == tenant.Access.WorkspaceId);
        Assert.Equal(AdministrationProblem.NotAllowed, await Workspaces.DeleteAsync(administrator, tenant.Access.WorkspaceId, "Walked", Token));
    }

    [Fact]
    public async Task Settings_LimitWorkspacesAndPasswords()
    {
        var administrator = await SignablePersonAsync(InstallationRole.Administrator);
        var person = await SignablePersonAsync(InstallationRole.Standard);
        var workspaces = new WorkspaceService(Database.Web, Database.Sessions, new(), TimeProvider.System);
        var signIn = new SignInService(Database.Web, TimeProvider.System);

        Assert.True(await workspaces.MayCreateAsync(person, Token));
        Assert.Equal(AdministrationProblem.None, await Installation.SaveAsync(administrator, new(false, WorkspaceCreation.Administrators, false), Token));
        Assert.False(await workspaces.MayCreateAsync(person, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, (await workspaces.CreateAsync(person, "New", Token)).Problem);
        Assert.Equal(WorkspaceProblem.None, (await workspaces.CreateAsync(administrator, "New", Token)).Problem);
        Assert.Null(await signIn.SignInAsync($"{person:N}@example.test", Password, Token));
        Assert.NotNull(await signIn.SignInAsync($"{administrator:N}@example.test", Password, Token));

        await Installation.SaveAsync(administrator, new(true, WorkspaceCreation.Everyone, false), Token);
        Assert.NotNull(await signIn.SignInAsync($"{person:N}@example.test", Password, Token));
    }

    private async Task<Guid> SignablePersonAsync(InstallationRole role)
    {
        var person = await Database.AddPersonAsync(role: role);
        var hash = new Microsoft.AspNetCore.Identity.PasswordHasher<object>().HashPassword(person, Password);
        await Database.ExecuteAsync($"update people set password_hash = '{hash}' where id = '{person}'");
        return person;
    }

    public sealed class OwnDatabase : IAsyncLifetime
    {
        public TestDatabase Database { get; } = new();

        public ValueTask InitializeAsync() => Database.InitializeAsync();

        public ValueTask DisposeAsync() => Database.DisposeAsync();
    }
}
