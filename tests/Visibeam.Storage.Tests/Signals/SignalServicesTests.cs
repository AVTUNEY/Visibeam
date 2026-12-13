using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Signals;

public sealed class SignalServicesTests(TestDatabase database)
{
    private static readonly AlertCondition _busy = new(AlertMetric.Visitors, null, AlertTest.Above, 10, AlertPeriod.Day);
    private static readonly TimeZoneInfo _berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

    private readonly FakeTimeProvider _clock = new(new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private AlertService Alerts => new(database.Sessions, _clock);

    private ReportScheduleService Schedules => new(database.Sessions, _clock);

    [Fact]
    public async Task Rule_StartsWithTheCurrentDayOfTheOwner()
    {
        var tenant = await database.CreateTenantAsync();
        await database.ExecuteAsync($"update people set time_zone = 'Asia/Tbilisi' where id = '{tenant.PersonId}'");

        Assert.Equal(SignalProblem.None, await SaveRuleAsync(tenant.Access, tenant.SiteId, null, tenant.PersonId));

        var rule = Assert.Single(await Alerts.RulesAsync(tenant.Access, tenant.SiteId, Token));
        Assert.Equal((_busy, "Asia/Tbilisi"), (rule.Condition, rule.TimeZone));
        Assert.Equal(new DateTimeOffset(2026, 3, 9, 20, 0, 0, TimeSpan.Zero), rule.NextFrom);
        Assert.Equal(new DateTimeOffset(2026, 3, 10, 20, 5, 0, TimeSpan.Zero), rule.DueAt);
    }

    [Fact]
    public async Task Rule_ThatResumes_SkipsTheTimeItWasPaused()
    {
        var tenant = await database.CreateTenantAsync();
        await SaveRuleAsync(tenant.Access, tenant.SiteId, null, tenant.PersonId);
        var id = Assert.Single(await Alerts.RulesAsync(tenant.Access, tenant.SiteId, Token)).Id;

        await Alerts.PauseAsync(tenant.Access, tenant.SiteId, id, true, Token);
        _clock.Advance(TimeSpan.FromDays(20));
        await Alerts.PauseAsync(tenant.Access, tenant.SiteId, id, false, Token);

        Assert.Equal(new DateTimeOffset(2026, 3, 29, 22, 0, 0, TimeSpan.Zero), Assert.Single(await Alerts.RulesAsync(tenant.Access, tenant.SiteId, Token)).NextFrom);
    }

    [Fact]
    public async Task Schedule_KeepsItsLocalHourAcrossTheClockChange()
    {
        var tenant = await database.CreateTenantAsync();
        _clock.SetUtcNow(new(2026, 3, 28, 12, 0, 0, TimeSpan.Zero));

        await Schedules.SaveAsync(tenant.Access, tenant.SiteId, null, new(ReportRhythm.Weekly, 8, [tenant.PersonId]), _berlin, Token);

        Assert.Equal(new DateTimeOffset(2026, 3, 30, 6, 0, 0, TimeSpan.Zero), Assert.Single(await Schedules.ListAsync(tenant.Access, tenant.SiteId, Token)).DueAt);
    }

    [Fact]
    public async Task Schedule_MovedToAnHourThatHasPassed_IsSentNowInsteadOfNextWeek()
    {
        var tenant = await database.CreateTenantAsync();
        _clock.SetUtcNow(new(2026, 3, 16, 9, 0, 0, TimeSpan.Zero));
        await Schedules.SaveAsync(tenant.Access, tenant.SiteId, null, new(ReportRhythm.Weekly, 10, [tenant.PersonId]), TimeZoneInfo.Utc, Token);
        var schedule = Assert.Single(await Schedules.ListAsync(tenant.Access, tenant.SiteId, Token));
        Assert.Equal(new(2026, 3, 16, 10, 0, 0, TimeSpan.Zero), schedule.DueAt);

        await Schedules.SaveAsync(tenant.Access, tenant.SiteId, schedule.Id, new(ReportRhythm.Weekly, 8, [tenant.PersonId]), TimeZoneInfo.Utc, Token);
        Assert.Equal(_clock.GetUtcNow(), Assert.Single(await Schedules.ListAsync(tenant.Access, tenant.SiteId, Token)).DueAt);

        _clock.SetUtcNow(new(2026, 3, 18, 9, 0, 0, TimeSpan.Zero));
        await Schedules.SaveAsync(tenant.Access, tenant.SiteId, schedule.Id, new(ReportRhythm.Weekly, 9, [tenant.PersonId]), TimeZoneInfo.Utc, Token);
        Assert.Equal(new(2026, 3, 23, 9, 0, 0, TimeSpan.Zero), Assert.Single(await Schedules.ListAsync(tenant.Access, tenant.SiteId, Token)).DueAt);
    }

    [Fact]
    public async Task InvalidDrafts_AreRefused()
    {
        var tenant = await database.CreateTenantAsync();
        var stranger = (await database.CreateTenantAsync()).PersonId;
        (AlertCondition Condition, Guid Person, SignalProblem Problem)[] drafts =
        [
            (_busy with { Threshold = null }, tenant.PersonId, SignalProblem.ThresholdRequired),
            (_busy with { Metric = AlertMetric.Event, EventName = " " }, tenant.PersonId, SignalProblem.EventRequired),
            (_busy, stranger, SignalProblem.RecipientRequired),
        ];

        foreach (var (condition, person, problem) in drafts)
        {
            Assert.Equal(problem, await Alerts.SaveAsync(tenant.Access, tenant.SiteId, null, new(condition, [person]), _berlin, Token));
        }

        Assert.Equal(SignalProblem.RecipientRequired, await Schedules.SaveAsync(tenant.Access, tenant.SiteId, null, new(ReportRhythm.Weekly, 8, [stranger]), _berlin, Token));
        Assert.Empty(await Alerts.RulesAsync(tenant.Access, tenant.SiteId, Token));
    }

    [Fact]
    public async Task Viewers_CannotChangeAnythingAndSeeNoAddresses()
    {
        var (tenant, rule, schedule) = await FilledAsync();
        var viewer = new WorkspaceAccess(tenant.Access.WorkspaceId, "", "", WorkspaceRole.Viewer);

        Assert.Equal(SignalProblem.NotAllowed, await SaveRuleAsync(viewer, tenant.SiteId, null, tenant.PersonId));
        Assert.Equal(SignalProblem.NotAllowed, await Alerts.PauseAsync(viewer, tenant.SiteId, rule, true, Token));
        Assert.Equal(SignalProblem.NotAllowed, await Alerts.DeleteAsync(viewer, tenant.SiteId, rule, Token));
        Assert.Equal(SignalProblem.NotAllowed, await Schedules.SaveAsync(viewer, tenant.SiteId, null, new(ReportRhythm.Weekly, 8, [tenant.PersonId]), _berlin, Token));
        Assert.Equal(SignalProblem.NotAllowed, await Schedules.PauseAsync(viewer, tenant.SiteId, schedule, true, Token));
        Assert.Equal(SignalProblem.NotAllowed, await Schedules.DeleteAsync(viewer, tenant.SiteId, schedule, Token));
        Assert.Empty(await new SignalMembers(database.Sessions).ListAsync(viewer, Token));
        Assert.Single(await Alerts.RulesAsync(viewer, tenant.SiteId, Token));
    }

    [Fact]
    public async Task AnotherWorkspace_CanNeitherReadNorChange()
    {
        var (theirs, rule, schedule) = await FilledAsync();
        var mine = await database.CreateTenantAsync();

        Assert.Empty(await Alerts.RulesAsync(mine.Access, theirs.SiteId, Token));
        Assert.Empty(await Alerts.AlertsAsync(mine.Access, theirs.SiteId, DateTimeOffset.MinValue, 10, Token));
        Assert.Empty(await Schedules.ListAsync(mine.Access, theirs.SiteId, Token));
        Assert.Empty(await Schedules.DeliveriesAsync(mine.Access, theirs.SiteId, 10, Token));
        Assert.Equal(SignalProblem.NotFound, await SaveRuleAsync(mine.Access, theirs.SiteId, null, mine.PersonId));
        Assert.Equal(SignalProblem.NotFound, await SaveRuleAsync(mine.Access, mine.SiteId, rule, mine.PersonId));
        Assert.Equal(SignalProblem.NotFound, await Alerts.PauseAsync(mine.Access, theirs.SiteId, rule, true, Token));
        Assert.Equal(SignalProblem.NotFound, await Alerts.DeleteAsync(mine.Access, theirs.SiteId, rule, Token));
        Assert.Equal(SignalProblem.NotFound, await Schedules.SaveAsync(mine.Access, theirs.SiteId, null, new(ReportRhythm.Weekly, 8, [mine.PersonId]), _berlin, Token));
        Assert.Equal(SignalProblem.NotFound, await Schedules.PauseAsync(mine.Access, theirs.SiteId, schedule, true, Token));
        Assert.Equal(SignalProblem.NotFound, await Schedules.DeleteAsync(mine.Access, theirs.SiteId, schedule, Token));
        Assert.DoesNotContain(await new SignalMembers(database.Sessions).ListAsync(mine.Access, Token), member => member.PersonId == theirs.PersonId);
    }

    [Theory]
    [InlineData("alert_rules")]
    [InlineData("alerts")]
    [InlineData("report_schedules")]
    [InlineData("report_deliveries")]
    public async Task Tables_AreClosedToOtherWorkspacesAndLeaveWithTheSite(string table)
    {
        var (theirs, _, _) = await FilledAsync();
        var mine = await database.CreateTenantAsync();

        Assert.Equal(1L, await CountAsync(theirs, table, theirs.SiteId));
        Assert.Equal(0L, await CountAsync(mine, table, theirs.SiteId));
        await using (var session = await database.Sessions.OpenAsync(mine.Access, Token))
        {
            await using var command = session.Command($"delete from {table}");
            Assert.Equal(0, await command.ExecuteNonQueryAsync(Token));
            await session.CommitAsync(Token);
        }

        await database.ExecuteAsync($"delete from sites where id = '{theirs.SiteId}'");
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from {table} where site_id = '{theirs.SiteId}'"));
    }

    private async Task<long> CountAsync(TestTenant tenant, string table, Guid siteId)
    {
        await using var session = await database.Sessions.OpenAsync(tenant.Access, Token);
        await using var command = session.Command($"select count(*) from {table} where site_id = '{siteId}'");
        return (long)(await command.ExecuteScalarAsync(Token))!;
    }

    private Task<SignalProblem> SaveRuleAsync(WorkspaceAccess access, Guid siteId, Guid? ruleId, Guid personId) =>
        Alerts.SaveAsync(access, siteId, ruleId, new(_busy, [personId]), _berlin, Token);

    private async Task<(TestTenant Tenant, Guid Rule, Guid Schedule)> FilledAsync()
    {
        var tenant = await database.CreateTenantAsync();
        await SaveRuleAsync(tenant.Access, tenant.SiteId, null, tenant.PersonId);
        await Schedules.SaveAsync(tenant.Access, tenant.SiteId, null, new(ReportRhythm.Weekly, 8, [tenant.PersonId]), _berlin, Token);
        var (rule, schedule) = await FindAsync(tenant);
        var (now, window) = (_clock.GetUtcNow(), new DateRange(rule.NextFrom, rule.NextFrom.AddDays(1)));
        await using var session = await database.Sessions.OpenAsync(tenant.Access, Token);
        Assert.True(await AlertLedger.FireAsync(session, rule, window, 12, null, now, Token));
        Assert.False(await AlertLedger.FireAsync(session, rule, window, 12, null, now, Token));
        Assert.True(await ReportLedger.RecordAsync(session, schedule, window, true, 1, now, Token));
        Assert.False(await ReportLedger.RecordAsync(session, schedule, window, true, 1, now, Token));
        await session.CommitAsync(Token);
        return (tenant, rule.Id, schedule.Id);
    }

    private async Task<(AlertRule Rule, ReportSchedule Schedule)> FindAsync(TestTenant tenant) =>
        (Assert.Single(await Alerts.RulesAsync(tenant.Access, tenant.SiteId, Token)), Assert.Single(await Schedules.ListAsync(tenant.Access, tenant.SiteId, Token)));
}
