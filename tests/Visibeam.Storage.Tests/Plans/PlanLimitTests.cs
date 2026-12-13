using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Sites;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Moving;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Workspaces;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Plans;

public sealed class PlanLimitTests(TestDatabase database)
{
    private readonly FakeTimeProvider _clock = new(EventBuilder.Start);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private SiteService Sites => new(database.Sessions, new(), _clock);

    private InvitationService Invitations => new(database.Web, database.Sessions, _clock);

    private TrackedAddressService Addresses => new(database.Sessions, _clock);

    [Fact]
    public async Task Sites_StopAtTheLimitAlsoWhenAddedAtTheSameTime()
    {
        var tenant = await database.CreateTenantAsync();
        await database.GiveAsync(tenant, new() { Sites = 3 });

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(index => Sites.CreateAsync(tenant.Access, $"Site {index}", "shop.example", Token)));

        Assert.Equal(2, answers.Count(static answer => answer.Problem == SiteProblem.None));
        Assert.Equal(6, answers.Count(static answer => answer.Problem == SiteProblem.PlanLimitReached));
        Assert.Equal(TrackedAddressProblem.None, (await Addresses.CreateAsync(tenant.Access, new(SiteKind.Pixel, "Letter", null, null), Token)).Problem);
    }

    [Fact]
    public async Task Members_StopAtTheLimit()
    {
        var tenant = await database.CreateTenantAsync();
        await database.GiveAsync(tenant, new() { Members = 2 });
        var (code, _) = await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Viewer, InvitationLifetime.Week, Token);

        Assert.Equal(WorkspaceProblem.None, (await Invitations.AcceptAsync(await database.AddPersonAsync(), code!, Token)).Problem);
        Assert.Equal(WorkspaceProblem.PlanLimitReached, (await Invitations.AcceptAsync(await database.AddPersonAsync(), code!, Token)).Problem);
        Assert.Equal(WorkspaceProblem.PlanLimitReached, (await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Viewer, InvitationLifetime.Week, Token)).Problem);
        Assert.Equal(2L, await database.ScalarAsync<long>($"select count(*) from memberships where workspace_id = '{tenant.Access.WorkspaceId}'"));
    }

    [Fact]
    public async Task Move_RespectsThePlanOfTheReceiver()
    {
        var (source, full) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        await database.GiveAsync(full, new() { Sites = 1 });
        await database.JoinAsync(full, source.PersonId, WorkspaceRole.Manager);
        var move = new SiteMove(database.Web, database.Sessions, database.Workspaces, new(), _clock, NullLogger<SiteMove>.Instance);

        Assert.Equal(MoveProblem.PlanLimitReached, await move.RequestAsync(source.Access, source.SiteId, full.Access.WorkspaceId, Token));
        Assert.NotNull(await database.Sites.FindAsync(source.Access, source.SiteId, Token));

        await database.GiveAsync(full, new() { Sites = 2 });
        Assert.Equal(MoveProblem.None, await move.RequestAsync(source.Access, source.SiteId, full.Access.WorkspaceId, Token));
    }

    [Fact]
    public async Task AnOverduePayment_StopsNewThingsAfterTheDaysOfThePlan()
    {
        var tenant = await database.CreateTenantAsync();
        await database.GiveAsync(tenant, new() { WhenPastDue = PastDueRule.NothingNew, PastDueDays = 7 });
        var (code, _) = await Invitations.CreateAsync(tenant.Access, WorkspaceRole.Viewer, InvitationLifetime.Unlimited, Token);
        await database.MissPaymentAsync(tenant, _clock.GetUtcNow());

        _clock.Advance(TimeSpan.FromDays(6));
        Assert.Equal(SiteProblem.None, (await Sites.CreateAsync(tenant.Access, "Another", "another.example", Token)).Problem);

        _clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(SiteProblem.PaymentOverdue, (await Sites.CreateAsync(tenant.Access, "Third", "third.example", Token)).Problem);
        Assert.Equal(TrackedAddressProblem.PaymentOverdue, (await Addresses.CreateAsync(tenant.Access, new(SiteKind.Pixel, "Letter", null, null), Token)).Problem);
        Assert.Equal(WorkspaceProblem.PaymentOverdue, (await Invitations.AcceptAsync(await database.AddPersonAsync(), code!, Token)).Problem);
        Assert.Equal(SiteProblem.None, await Sites.ChangeAsync(tenant.Access, tenant.SiteId, "Renamed", "shop.example", Token));
    }
}
