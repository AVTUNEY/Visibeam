using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Auditing;

public sealed class AuditLogTests(TestDatabase database)
{
    private const int Most = 50;

    private readonly FakeTimeProvider _clock = new(EventBuilder.Start) { AutoAdvanceAmount = TimeSpan.FromSeconds(1) };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private AuditLog Log => new(database.Sessions, _clock);

    [Fact]
    public async Task Actions_AreRecordedWithWhoWhatAndWhere()
    {
        var tenant = await database.CreateTenantAsync("Acme");
        var viewer = await database.JoinAsync(tenant, WorkspaceRole.Viewer);
        var sites = new SiteService(database.Sessions, new(), _clock);
        await sites.CreateAsync(tenant.Access, "Blog", "blog.example", Token);
        await sites.ChangeAsync(tenant.Access, tenant.SiteId, "Store", "store.example", Token);
        await sites.ResetAsync(tenant.Access, tenant.SiteId, "Store", Token);
        await sites.DeleteAsync(tenant.Access, tenant.SiteId, "Store", Token);
        await sites.DeleteAsync(tenant.Access, tenant.SiteId, "wrong", Token);
        await new MemberService(database.Sessions, _clock).ChangeRoleAsync(tenant.Access, viewer.PersonId!.Value, WorkspaceRole.Member, Token);
        await Log.RecordAsync(tenant.Access, new(AuditAction.DataExported, "Store", null, "pages"), Token);

        var rows = (await Log.ListAsync(tenant.Access, AuditFilter.None, Most, Token))!;

        Assert.Equal(
            [
                new(AuditAction.DataExported, "Store", null, "pages"),
                new(AuditAction.MemberRoleChanged, "Viewer", "Viewer", "Member"),
                new(AuditAction.SiteDeleted, "Store"),
                new(AuditAction.SiteReset, "Store"),
                new(AuditAction.SiteChanged, "Store", "Shop, shop.example", "Store, store.example"),
                new(AuditAction.SiteCreated, "Blog"),
            ],
            rows.Select(static row => row.Fact));
        Assert.All(rows, static row => Assert.Equal(("Test", "Acme"), (row.Person, row.Workspace)));
        Assert.Single((await Log.ListAsync(tenant.Access, new() { Action = AuditAction.SiteReset }, Most, Token))!);
        Assert.Equal(6, (await Log.ListAsync(tenant.Access, new() { Person = "tES" }, Most, Token))!.Count);
        Assert.Empty((await Log.ListAsync(tenant.Access, new() { Person = "%" }, Most, Token))!);
        Assert.Empty((await Log.ListAsync(tenant.Access, new() { Until = rows[^1].OccurredAt }, Most, Token))!);
        Assert.Single((await Log.ListAsync(tenant.Access, new() { From = rows[0].OccurredAt }, Most, Token))!);
        var page = (await Log.ListAsync(tenant.Access, AuditFilter.None, 4, Token))!;
        Assert.Equal(rows.Skip(4), await Log.ListAsync(tenant.Access, new() { After = new(page[^1].OccurredAt, page[^1].Id) }, 4, Token));
    }

    [Fact]
    public async Task Entries_AreForManagersOfTheWorkspaceOnly()
    {
        var tenant = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        await Log.RecordAsync(theirs.Access, new(AuditAction.DataExported, "secret"), Token);

        Assert.Empty((await Log.ListAsync(tenant.Access, AuditFilter.None, Most, Token))!);
        Assert.Single((await Log.ListAsync(await database.JoinAsync(theirs, WorkspaceRole.Manager), AuditFilter.None, Most, Token))!);
        Assert.Null(await Log.ListAsync(await database.JoinAsync(theirs, WorkspaceRole.Member), AuditFilter.None, Most, Token));
        Assert.Null(await Log.ListAsync(await database.JoinAsync(theirs, WorkspaceRole.Viewer), AuditFilter.None, Most, Token));
    }

    [Theory]
    [InlineData("update audit_entries set subject = 'x'")]
    [InlineData("delete from audit_entries")]
    [InlineData("truncate audit_entries")]
    public async Task Entries_CannotBeChangedOrRemoved(string sql)
    {
        var tenant = await database.CreateTenantAsync();
        await using var session = await database.Sessions.OpenAsync(tenant.Access, Token);
        await using var command = session.Command(sql);

        var refusal = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Token));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, refusal.SqlState);
    }

    [Fact]
    public async Task Entries_CannotBeWrittenIntoAnotherWorkspaceOrTheInstallation()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        foreach (var workspace in new[] { $"'{theirs.Access.WorkspaceId}'", "null" })
        {
            await using var session = await database.Sessions.OpenAsync(mine.Access, Token);
            await using var command = session.Command($"insert into audit_entries (id, workspace_id, occurred_at, action) values (gen_random_uuid(), {workspace}, now(), 1)");
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Token))).SqlState);
        }
    }
}
