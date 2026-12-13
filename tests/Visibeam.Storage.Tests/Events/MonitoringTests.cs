using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Workspaces;
using Visibeam.Ingestion.Events;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Events;
using Visibeam.Storage.Monitoring;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Tests.Erasing;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Events;

[Collection(ErasureRuns.Name)]
public sealed class MonitoringTests(TestDatabase database)
{
    private static readonly Guid _issue = EventBuilder.IssueId("broken");

    private readonly FakeTimeProvider _clock = new(EventBuilder.Start);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task VitalsAndErrors_JoinTheVisitWithoutChangingIt()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        var vitals = events.Vitals(9, new(2500.5, 80, 0.05, null, 120));
        await StoreAsync(events.View(0), vitals, events.Error(20, "broken"));
        await StoreAsync(vitals);

        Assert.Equal(1L, await CountAsync(tenant, "events"));
        Assert.Equal(1L, await CountAsync(tenant, "vitals", "and lcp = 2500.5 and fcp is null and path = '/' and browser = 'Chrome'"));
        Assert.Equal(1L, await CountAsync(tenant, "visits", "and views = 1 and custom_events = 0 and ended_at = started_at"));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(distinct visit_id) from (select visit_id from events where site_id = '{tenant.SiteId}' union all select visit_id from vitals where site_id = '{tenant.SiteId}' union all select visit_id from error_occurrences where site_id = '{tenant.SiteId}') as all_rows"));
    }

    [Fact]
    public async Task Issues_KeepTheirFirstAndLastMoment()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        await StoreAsync(events.Error(10, "broken"), events.Error(12, "broken"), events.Error(11, "other"));
        await StoreAsync(events.Error(5, "broken"));

        Assert.Equal(2L, await CountAsync(tenant, "error_issues"));
        Assert.Equal(1L, await CountAsync(tenant, "error_issues", "and first_seen_at = '2026-03-10 10:05Z' and last_seen_at = '2026-03-10 10:12Z' and status = 1"));
    }

    [Fact]
    public async Task ResolvedIssues_OpenAgainWhenTheyReturn_AndIgnoredOnesStayIgnored()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        await StoreAsync(events.Error(0, "broken"));
        await ChangeAsync(tenant, IssueStatus.Resolved, minute: 10);
        await StoreAsync(events.Error(9, "broken"));
        Assert.Equal(1L, await CountAsync(tenant, "error_issues", "and status = 2 and reopened_at is null"));

        await StoreAsync(events.Error(15, "broken"));
        Assert.Equal(1L, await CountAsync(tenant, "error_issues", "and status = 1 and reopened_at = '2026-03-10 10:15Z'"));

        await ChangeAsync(tenant, IssueStatus.Ignored, minute: 20);
        await StoreAsync(events.Error(25, "broken"));
        Assert.Equal(1L, await CountAsync(tenant, "error_issues", "and status = 3 and reopened_at is null"));
    }

    [Fact]
    public async Task Status_IsChangedOnlyByMembersInTheirWorkspace()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        await StoreAsync(new EventBuilder(theirs).Error(0, "broken"));
        var service = new IssueService(database.Sessions, _clock);
        var viewer = new WorkspaceAccess(theirs.Access.WorkspaceId, "", "", WorkspaceRole.Viewer);

        Assert.Equal(IssueChange.NotFound, await service.SetStatusAsync(mine.Access, theirs.SiteId, _issue, IssueStatus.Resolved, Token));
        Assert.Equal(IssueChange.NotAllowed, await service.SetStatusAsync(viewer, theirs.SiteId, _issue, IssueStatus.Resolved, Token));
        Assert.Equal(IssueChange.NotFound, await service.SetStatusAsync(theirs.Access, theirs.SiteId, Guid.NewGuid(), IssueStatus.Resolved, Token));
        Assert.Equal(1L, await CountAsync(theirs, "error_issues", "and status = 1"));
    }

    [Fact]
    public async Task Reset_KeepsAnIssueThatHappenedAgainAndForgetsItsPast()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        await StoreAsync(events.Error(0, "broken"), events.Error(1, "old"), events.Vitals(2, new(1, 1, 1, 1, 1)));
        _clock.SetUtcNow(EventBuilder.Start.AddMinutes(10));
        await new SiteService(database.Sessions, new(), _clock).ResetAsync(tenant.Access, tenant.SiteId, "Shop", Token);
        await StoreAsync(events.Error(12, "broken"), events.Vitals(13, new(1, 1, 1, 1, 1)));

        await new SiteErasure(database.Web, database.Sessions, new FakeTimeProvider(EventBuilder.Start.AddMinutes(20)) { AutoAdvanceAmount = TimeSpan.Zero }, NullLogger<SiteErasure>.Instance).RunAsync(Token);

        Assert.Equal(1L, await CountAsync(tenant, "error_issues"));
        Assert.Equal(1L, await CountAsync(tenant, "error_issues", "and first_seen_at = '2026-03-10 10:12Z'"));
        Assert.Equal(1L, await CountAsync(tenant, "error_occurrences"));
        Assert.Equal(1L, await CountAsync(tenant, "vitals"));
    }

    private async Task ChangeAsync(TestTenant tenant, IssueStatus status, int minute)
    {
        _clock.SetUtcNow(EventBuilder.Start.AddMinutes(minute));
        Assert.Equal(IssueChange.Done, await new IssueService(database.Sessions, _clock).SetStatusAsync(tenant.Access, tenant.SiteId, _issue, status, Token));
    }

    private Task StoreAsync(params CollectedEvent[] events) => new PostgresEventStore(database.Collector).WriteAsync(events, Token);

    private Task<long> CountAsync(TestTenant tenant, string table, string condition = "") =>
        database.ScalarAsync<long>($"select count(*) from {table} where site_id = '{tenant.SiteId}' {condition}");
}
