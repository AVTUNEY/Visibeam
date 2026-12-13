using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Keys;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Keys;

public sealed class KeyTests(TestDatabase database)
{
    private readonly FakeTimeProvider _clock = new(EventBuilder.Start);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private KeyService Keys => new(database.Web, _clock);

    private KeyDirectory Directory => new(database.Web, _clock);

    [Fact]
    public async Task Key_OpensTheChosenWorkspacesOnly()
    {
        var tenant = await database.CreateTenantAsync();
        var second = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        await database.JoinAsync(second, tenant.PersonId, WorkspaceRole.Member);

        var key = await CreateAsync(tenant.PersonId, true, tenant.Access.WorkspaceId);
        var access = (await Directory.FindAsync(key, Token))!;

        var only = Assert.Single(access.Workspaces);
        Assert.Equal((tenant.Access.WorkspaceId, tenant.PersonId), (only.WorkspaceId, only.PersonId!.Value));
        Assert.Equal(tenant.SiteId, Assert.Single(await database.Sites.ListAsync(only, Token)).Id);
        Assert.Null(await database.Sites.FindAsync(only, theirs.SiteId, Token));
        Assert.Null(await database.Sites.FindAsync(only, second.SiteId, Token));
        Assert.Equal(KeyProblem.WorkspaceRequired, (await Keys.CreateAsync(tenant.PersonId, Draft(false, theirs.Access.WorkspaceId), Token)).Problem);
        Assert.Equal(KeyProblem.WorkspaceRequired, (await Keys.CreateAsync(tenant.PersonId, Draft(false, tenant.Access.WorkspaceId, theirs.Access.WorkspaceId), Token)).Problem);
    }

    [Fact]
    public async Task ReadingKey_ChangesNothing()
    {
        var tenant = await database.CreateTenantAsync();
        var access = await OnlyAsync(await CreateAsync(tenant.PersonId, false, tenant.Access.WorkspaceId));

        Assert.Equal(WorkspaceRole.Viewer, access.Role);
        Assert.Equal(SiteProblem.NotAllowed, (await database.Sites.CreateAsync(access, "Another", "another.example", Token)).Problem);
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from sites where workspace_id = '{tenant.Access.WorkspaceId}'"));
    }

    [Fact]
    public async Task ChangingKey_OfAnOwnerReachesNoPeople()
    {
        var tenant = await database.CreateTenantAsync();
        var member = await database.JoinAsync(tenant, WorkspaceRole.Viewer);
        var access = await OnlyAsync(await CreateAsync(tenant.PersonId, true, tenant.Access.WorkspaceId));
        using var wake = new WorkSignal<SiteErasure>();
        var workspaces = new WorkspaceService(database.Web, database.Sessions, wake, _clock);
        var members = new MemberService(database.Sessions, _clock);

        Assert.Equal(WorkspaceRole.Member, access.Role);
        Assert.Equal(SiteProblem.None, (await database.Sites.CreateAsync(access, "Another", "another.example", Token)).Problem);
        Assert.Equal(WorkspaceProblem.NotAllowed, await members.ChangeRoleAsync(access, member.PersonId!.Value, WorkspaceRole.Owner, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await members.RemoveAsync(access, member.PersonId!.Value, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await workspaces.RenameAsync(access, "Taken", Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await workspaces.RequireSecondFactorAsync(access, true, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await workspaces.DeleteAsync(access, tenant.Access.Name, Token));
        Assert.Equal(WorkspaceProblem.NotAllowed, await members.LeaveAsync(access, Token));
        Assert.Null(await new AuditLog(database.Sessions, _clock).ListAsync(access, AuditFilter.None, 10, Token));
    }

    [Fact]
    public async Task Key_FollowsThePersonAtEveryMoment()
    {
        var tenant = await database.CreateTenantAsync();
        var person = await database.AddPersonAsync();
        await database.JoinAsync(tenant, person, WorkspaceRole.Member);
        var key = await CreateAsync(person, true, tenant.Access.WorkspaceId);
        var before = await OnlyAsync(key);
        Assert.Equal(WorkspaceRole.Member, before.Role);

        await database.ExecuteAsync($"update memberships set role = {(int)WorkspaceRole.Viewer} where person_id = '{person}'");
        Assert.Equal(WorkspaceRole.Viewer, (await OnlyAsync(key)).Role);
        await Assert.ThrowsAsync<AccessChangedException>(() => database.Sites.ListAsync(before, Token));

        await database.ExecuteAsync($"update memberships set role = {(int)WorkspaceRole.Owner} where person_id = '{person}'");
        await database.ExecuteAsync($"update people set role = {(int)InstallationRole.ViewOnly} where id = '{person}'");
        Assert.Equal(WorkspaceRole.Viewer, (await OnlyAsync(key)).Role);

        await database.ExecuteAsync($"delete from memberships where person_id = '{person}'");
        Assert.Empty((await Directory.FindAsync(key, Token))!.Workspaces);
        Assert.Empty(Assert.Single(await Keys.ListAsync(person, Token)).Workspaces);

        await database.ExecuteAsync($"update people set disabled_at = now() where id = '{person}'");
        Assert.Null(await Directory.FindAsync(key, Token));
    }

    [Fact]
    public async Task Key_EndsWithItsDayAndWhenRevoked()
    {
        var tenant = await database.CreateTenantAsync();
        var stranger = await database.CreateTenantAsync();
        Assert.Equal(KeyProblem.DayInThePast, (await Keys.CreateAsync(tenant.PersonId, Draft(false, tenant.Access.WorkspaceId) with { ExpiresAt = _clock.GetUtcNow() }, Token)).Problem);
        var creation = await Keys.CreateAsync(tenant.PersonId, Draft(false, tenant.Access.WorkspaceId) with { ExpiresAt = _clock.GetUtcNow().AddDays(1) }, Token);
        Assert.NotNull(await Directory.FindAsync(creation.Key!, Token));
        _clock.Advance(TimeSpan.FromDays(1));
        Assert.Null(await Directory.FindAsync(creation.Key!, Token));

        var lasting = await CreateAsync(tenant.PersonId, false, tenant.Access.WorkspaceId);
        var row = (await Keys.ListAsync(tenant.PersonId, Token))[0];
        Assert.Empty(await Keys.ListAsync(stranger.PersonId, Token));
        await Keys.RevokeAsync(stranger.PersonId, row.Id, Token);
        Assert.NotNull(await Directory.FindAsync(lasting, Token));
        await Keys.RevokeAsync(tenant.PersonId, row.Id, Token);
        Assert.Null(await Directory.FindAsync(lasting, Token));
    }

    [Fact]
    public async Task Key_IsStoredAsAHashWithItsLastUse()
    {
        var tenant = await database.CreateTenantAsync();
        var key = await CreateAsync(tenant.PersonId, false, tenant.Access.WorkspaceId);
        Assert.Null(Assert.Single(await Keys.ListAsync(tenant.PersonId, Token)).LastUsedAt);

        await Directory.FindAsync(key, Token);
        _clock.Advance(TimeSpan.FromSeconds(30));
        await Directory.FindAsync(key, Token);

        var row = Assert.Single(await Keys.ListAsync(tenant.PersonId, Token));
        Assert.Equal(_clock.GetUtcNow().AddSeconds(-30), row.LastUsedAt);
        Assert.StartsWith(row.Hint, key, StringComparison.Ordinal);
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from api_keys where api_keys::text like '%{key[8..]}%'"));
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from audit_entries where audit_entries::text like '%{key[8..]}%'"));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from audit_entries where action = {(int)AuditAction.KeyCreated} and person_id = '{tenant.PersonId}' and workspace_id is null"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("key_")]
    [InlineData("key_made-up")]
    [InlineData("made-up")]
    public async Task UnknownKey_OpensNothing(string key) => Assert.Null(await Directory.FindAsync(key, Token));

    [Fact]
    public async Task WebRole_CannotReadKeysWithoutKnowingThePerson()
    {
        var tenant = await database.CreateTenantAsync();
        await CreateAsync(tenant.PersonId, false, tenant.Access.WorkspaceId);
        await using var source = NpgsqlDataSource.Create(database.Options.WebConnection);
        foreach (var table in new[] { "api_keys", "api_key_workspaces" })
        {
            await using var command = source.CreateCommand($"select count(*) from {table}");
            Assert.Equal(0L, await command.ExecuteScalarAsync(Token));
        }

        await using var collector = NpgsqlDataSource.Create(database.Options.CollectorConnection);
        await using var lookup = collector.CreateCommand("select * from find_api_key('\\x00', now())");
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => lookup.ExecuteNonQueryAsync(Token))).SqlState);
    }

    [Fact]
    public async Task Keys_AreLimitedPerPerson()
    {
        var tenant = await database.CreateTenantAsync();
        await database.ExecuteAsync(
            $"insert into api_keys (id, person_id, name, key_hash, hint, may_change, created_at) select gen_random_uuid(), '{tenant.PersonId}', 'x', decode(md5('{tenant.PersonId}' || number), 'hex'), 'x', false, now() from generate_series(1, {KeyService.MostKeys}) as number");

        Assert.Equal(KeyProblem.TooMany, (await Keys.CreateAsync(tenant.PersonId, Draft(false, tenant.Access.WorkspaceId), Token)).Problem);
        Assert.Equal(KeyProblem.NameRequired, (await Keys.CreateAsync(tenant.PersonId, Draft(false, tenant.Access.WorkspaceId) with { Name = " " }, Token)).Problem);
    }

    private static KeyDraft Draft(bool mayChange, params Guid[] workspaces) => new("Export", mayChange, workspaces, null);

    private async Task<string> CreateAsync(Guid person, bool mayChange, params Guid[] workspaces) =>
        (await Keys.CreateAsync(person, Draft(mayChange, workspaces), Token)).Key!;

    private async Task<WorkspaceAccess> OnlyAsync(string key) => Assert.Single((await Directory.FindAsync(key, Token))!.Workspaces);
}
