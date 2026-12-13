using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Administration;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Plans;

public sealed class PlanServiceTests(TestDatabase database)
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 5, 3, 12, 0, 0, TimeSpan.Zero));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlanService Plans => new(database.Sessions, _clock);

    [Fact]
    public async Task Overview_ShowsTheMonthOfItsOwnWorkspace()
    {
        var (mine, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var plan = await database.GiveAsync(mine, new() { MonthlyEvents = 100 });
        await database.UseEventsAsync(mine, new(2026, 4, 30), 40);
        await database.UseEventsAsync(mine, new(2026, 5, 1), 50);
        await database.UseEventsAsync(mine, new(2026, 5, 3), 31);
        await database.UseEventsAsync(theirs, new(2026, 5, 3), 999);

        var overview = await Plans.ReadAsync(mine.Access, Token);

        Assert.Equal(plan.Code, overview.Standing.Plan.Code);
        Assert.Equal((81, new DateOnly(2026, 4, 30), UsageLevel.Near), (overview.Usage.Total, overview.Usage.Since!.Value, overview.Usage.LevelFor(plan)));
        Assert.Equal((1, 1), (overview.Sites, overview.Members));
        Assert.Equal(Plan.Unlimited, (await Plans.ReadAsync(theirs.Access, Token)).Standing.Plan.Code);
    }

    [Fact]
    public async Task Plan_IsChosenByOwnersOfThisWorkspaceOnly()
    {
        var (mine, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var plan = await database.GiveAsync(theirs, new() { Sites = 5 });
        var manager = await database.JoinAsync(mine, WorkspaceRole.Manager);
        var pretender = new WorkspaceAccess(theirs.Access.WorkspaceId, "", "", WorkspaceRole.Owner, mine.PersonId);

        Assert.Equal(PlanProblem.NotAllowed, await Plans.ChooseAsync(manager, plan, Token));
        await Assert.ThrowsAsync<AccessChangedException>(() => Plans.ChooseAsync(pretender, new(Plan.Unlimited), Token));
        await Assert.ThrowsAsync<AccessChangedException>(() => Plans.MarkPastDueAsync(pretender, Token));
        Assert.Equal(PlanProblem.None, await Plans.ChooseAsync(mine.Access, plan, Token));

        Assert.Equal(plan.Code, (await Plans.StandingAsync(mine.Access, Token)).Plan.Code);
        Assert.Equal(plan.Code, (await Plans.StandingAsync(theirs.Access, Token)).Plan.Code);
        Assert.Equal(1L, await database.ScalarAsync<long>(
            $"select count(*) from audit_entries where workspace_id = '{mine.Access.WorkspaceId}' and action = 90 and earlier = 'unlimited' and later = '{plan.Code}'"));
    }

    [Fact]
    public async Task Payment_EndsThePastDueStateAndKeepsTheAgeOfThePlan()
    {
        var tenant = await database.CreateTenantAsync();
        var plan = await database.GiveAsync(tenant, new() { WhenPastDue = PastDueRule.NoAccess, PastDueDays = 2 });
        Assert.Equal(PlanProblem.None, await Plans.MarkPastDueAsync(tenant.Access, Token));
        Assert.False(await Plans.IsClosedAsync(tenant.Access, Token));

        _clock.Advance(TimeSpan.FromDays(2));
        Assert.Equal(PlanProblem.None, await Plans.MarkPastDueAsync(tenant.Access, Token));
        Assert.True(await Plans.IsClosedAsync(tenant.Access, Token));

        await Plans.ChooseAsync(tenant.Access, plan, Token);
        Assert.False(await Plans.IsClosedAsync(tenant.Access, Token));
        Assert.Equal(1L, await database.ScalarAsync<long>(
            $"select count(*) from workspace_billing where workspace_id = '{tenant.Access.WorkspaceId}' and plan_since = '2000-01-01' and past_due_since is null"));
    }

    [Fact]
    public async Task Administrators_AssignPlansAndOthersDoNot()
    {
        var (mine, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var plan = await database.GiveAsync(mine, new() { Sites = 9 });
        var administrator = await database.AddPersonAsync("Admin", InstallationRole.Administrator);
        var service = new PlanAdministration(database.Web, database.Sessions, _clock);

        Assert.Equal(AdministrationProblem.NotAllowed, await service.AssignAsync(mine.PersonId, theirs.Access.WorkspaceId, plan, Token));
        Assert.Empty(await service.ListAsync(mine.PersonId, Token));
        Assert.Equal(AdministrationProblem.None, await service.AssignAsync(administrator, theirs.Access.WorkspaceId, plan, Token));

        Assert.Equal(plan.Code, (await service.ListAsync(administrator, Token))[theirs.Access.WorkspaceId].Plan.Code);
        Assert.Equal("Admin", await database.ScalarAsync<string>($"select person_name from audit_entries where workspace_id = '{theirs.Access.WorkspaceId}' and action = 90"));
    }

    [Fact]
    public async Task Registry_KeepsPlansThatAreNoLongerOffered()
    {
        var tenant = await database.CreateTenantAsync();
        var old = await database.GiveAsync(tenant, new() { Sites = 4 });

        await new PlanRegistry(database.Web, new(new())).SaveAsync(Token);

        Assert.Equal(4, (await Plans.StandingAsync(tenant.Access, Token)).Plan.Sites);
        Assert.False(await database.ScalarAsync<bool>($"select is_offered from plans where code = '{old.Code}'"));
        Assert.Equal("unlimited", await database.ScalarAsync<string>("select code from plans where is_standard"));
    }

    [Fact]
    public async Task Notice_IsSentOnceForEveryLevel()
    {
        var tenant = await database.CreateTenantAsync("Noticed");
        await database.GiveAsync(tenant, new() { MonthlyEvents = 100 });
        await database.JoinAsync(tenant, WorkspaceRole.Manager);
        await database.UseEventsAsync(tenant, new(2026, 5, 2), 79);
        Assert.Empty(await NoticesAsync(tenant));

        await database.UseEventsAsync(tenant, new(2026, 5, 3), 1);
        var notice = Assert.Single(await NoticesAsync(tenant));
        Assert.Equal((UsageLevel.Near, 80, tenant.PersonId), (notice.Level, notice.Usage.Total, Assert.Single(notice.Owners).PersonId));
        Assert.Empty(await NoticesAsync(tenant));

        await database.UseEventsAsync(tenant, new(2026, 5, 3), 20);
        await Assert.ThrowsAsync<IOException>(() => new UsageNotices(database.Web, database.Sessions, _clock).SendDueAsync(
            (found, _) => found.Access.WorkspaceId == tenant.Access.WorkspaceId ? throw new IOException() : Task.CompletedTask, Token));
        Assert.Equal(UsageLevel.Reached, Assert.Single(await NoticesAsync(tenant)).Level);
        Assert.Empty(await NoticesAsync(tenant));

        _clock.Advance(TimeSpan.FromDays(31));
        Assert.Empty(await NoticesAsync(tenant));
    }

    private async Task<IReadOnlyList<UsageNotice>> NoticesAsync(TestTenant tenant)
    {
        var found = new List<UsageNotice>();
        await new UsageNotices(database.Web, database.Sessions, _clock).SendDueAsync(
            (notice, _) =>
            {
                found.Add(notice);
                return Task.CompletedTask;
            },
            Token);
        return [.. found.Where(notice => notice.Access.WorkspaceId == tenant.Access.WorkspaceId)];
    }
}
