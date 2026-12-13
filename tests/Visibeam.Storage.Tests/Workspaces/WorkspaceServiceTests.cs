using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Tests.Erasing;
using Visibeam.Storage.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Workspaces;

[Collection(ErasureRuns.Name)]
public sealed class WorkspaceServiceTests(TestDatabase database)
{
    private readonly FakeTimeProvider _clock = new(EventBuilder.Start) { AutoAdvanceAmount = TimeSpan.Zero };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private WorkspaceService Workspaces => new(database.Web, database.Sessions, new(), _clock);

    [Fact]
    public async Task Creation_MakesAnOwnerAndAFreeAddress()
    {
        var person = await database.AddPersonAsync();
        var name = $"Bakery {person:N}";

        var first = await Workspaces.CreateAsync(person, name, Token);
        var second = await Workspaces.CreateAsync(person, name, Token);

        Assert.Equal(WorkspaceProblem.None, first.Problem);
        Assert.StartsWith($"{first.Slug}-", second.Slug, StringComparison.Ordinal);
        Assert.All(await database.Workspaces.ForPersonAsync(person, Token), static access => Assert.Equal(WorkspaceRole.Owner, access.Role));
        Assert.Equal(WorkspaceProblem.NameRequired, (await Workspaces.CreateAsync(person, " ", Token)).Problem);
        Assert.Equal(WorkspaceProblem.NotAllowed, (await Workspaces.CreateAsync(Guid.NewGuid(), name, Token)).Problem);
    }

    [Fact]
    public async Task Deletion_NeedsTheOwnerAndTheName()
    {
        var tenant = await database.CreateTenantAsync("Acme");
        var manager = await database.JoinAsync(tenant, WorkspaceRole.Manager);

        Assert.Equal(WorkspaceProblem.NotAllowed, await Workspaces.DeleteAsync(manager, "Acme", Token));
        Assert.Equal(WorkspaceProblem.NameDoesNotMatch, await Workspaces.DeleteAsync(tenant.Access, "acme", Token));
        Assert.Equal(WorkspaceProblem.None, await Workspaces.RenameAsync(manager, " Acme two ", Token));
        Assert.Equal("Acme two", (await database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, Token))!.Name);
    }

    [Fact]
    public async Task Deletion_EndsEveryAccessAtOnceAndLeavesNothing()
    {
        var site = await TestSite.CreateAsync(database);
        var theirs = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0), site.Events.Custom(1, "buy"));
        await theirs.StoreAsync(theirs.Events.View(0));
        var viewer = await database.JoinAsync(site.Tenant, WorkspaceRole.Viewer);
        _clock.Advance(TimeSpan.FromHours(1));

        Assert.Equal(WorkspaceProblem.None, await Workspaces.DeleteAsync(site.Tenant.Access, "Tenant", Token));
        await site.StoreAsync(site.Events.View(2));

        Assert.Empty(await database.Workspaces.ForPersonAsync(site.Tenant.PersonId, Token));
        Assert.Empty(await database.Workspaces.ForPersonAsync(viewer.PersonId!.Value, Token));
        await Assert.ThrowsAsync<AccessChangedException>(() => database.Sites.ListAsync(site.Tenant.Access, Token));
        await EraseAsync();
        _clock.Advance(TimeSpan.FromMinutes(2));
        await EraseAsync();
        await EraseAsync();
        foreach (var table in new[] { "sites", "events", "sessions", "visits", "event_receipts", "memberships", "audit_entries" })
        {
            Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from {table} where workspace_id = '{site.Tenant.Access.WorkspaceId}'"));
        }

        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from workspaces where id = '{site.Tenant.Access.WorkspaceId}'"));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from events where workspace_id = '{theirs.Tenant.Access.WorkspaceId}'"));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from audit_entries where workspace_id is null and action = 42 and person_id = '{site.Tenant.PersonId}'"));
    }

    private Task EraseAsync() => new SiteErasure(database.Web, database.Sessions, _clock, NullLogger<SiteErasure>.Instance).RunAsync(new(50, 50), Token);
}
