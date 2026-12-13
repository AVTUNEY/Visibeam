using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Signals;

public sealed class AlertService(TenantSessions sessions, TimeProvider clock)
{
    private const int MostRules = 50;

    public async Task<IReadOnlyList<AlertRule>> RulesAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.AlertRules.AsNoTracking()
            .Where(rule => rule.SiteId == siteId).OrderBy(static rule => rule.CreatedAt).ThenBy(static rule => rule.Id).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Alert>> AlertsAsync(WorkspaceAccess access, Guid siteId, DateTimeOffset since, int limit, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Alerts.AsNoTracking()
            .Where(alert => alert.SiteId == siteId && alert.FiredAt >= since)
            .OrderByDescending(static alert => alert.WindowFrom).ThenBy(static alert => alert.Id)
            .Take(limit).ToListAsync(cancellationToken);
    }

    public async Task<SignalProblem> SaveAsync(
        WorkspaceAccess access, Guid siteId, Guid? ruleId, AlertRuleDraft draft, TimeZoneInfo zone, CancellationToken cancellationToken) =>
        (await ChangeAsync(access, siteId, ruleId, draft, zone, cancellationToken)).Problem;

    public async Task<AlertRuleChange> ChangeAsync(
        WorkspaceAccess access, Guid siteId, Guid? ruleId, AlertRuleDraft draft, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        var condition = draft.Condition.Cleaned();
        if (Validate(access, condition) is var problem and not SignalProblem.None)
        {
            return new(null, problem);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (!await SiteHold.TakeAsync(session, siteId, cancellationToken))
        {
            return new(null, SignalProblem.NotFound);
        }

        var recipients = await SignalMembers.KeepMembersAsync(session, draft.Recipients, cancellationToken);
        if (recipients.Length == 0)
        {
            return new(null, SignalProblem.RecipientRequired);
        }

        var rule = ruleId is null
            ? await AddAsync(session, access, siteId, zone, cancellationToken)
            : await FindAsync(session, siteId, ruleId.Value, cancellationToken);
        if (rule is null)
        {
            return new(null, ruleId is null ? SignalProblem.TooMany : SignalProblem.NotFound);
        }

        Apply(rule, condition, recipients, ruleId is null || rule.Unit != condition.Unit);
        await session.CommitAsync(cancellationToken);
        return new(rule, SignalProblem.None);
    }

    public Task<SignalProblem> PauseAsync(WorkspaceAccess access, Guid siteId, Guid ruleId, bool isPaused, CancellationToken cancellationToken) =>
        ChangeAsync(
            access,
            siteId,
            ruleId,
            (_, rule) =>
            {
                if (rule.IsPaused && !isPaused)
                {
                    StartFromNow(rule, clock.GetUtcNow());
                }

                rule.IsPaused = isPaused;
                rule.UpdatedAt = clock.GetUtcNow();
            },
            cancellationToken);

    public Task<SignalProblem> DeleteAsync(WorkspaceAccess access, Guid siteId, Guid ruleId, CancellationToken cancellationToken) =>
        ChangeAsync(access, siteId, ruleId, static (session, rule) => session.Configuration.Remove(rule), cancellationToken);

    private async Task<SignalProblem> ChangeAsync(
        WorkspaceAccess access, Guid siteId, Guid ruleId, Action<TenantSession, AlertRule> change, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return SignalProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await FindAsync(session, siteId, ruleId, cancellationToken) is not { } rule)
        {
            return SignalProblem.NotFound;
        }

        change(session, rule);
        await session.CommitAsync(cancellationToken);
        return SignalProblem.None;
    }

    private async Task<AlertRule?> AddAsync(TenantSession session, WorkspaceAccess access, Guid siteId, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        if (await session.Configuration.AlertRules.CountAsync(rule => rule.SiteId == siteId, cancellationToken) >= MostRules)
        {
            return null;
        }

        var now = clock.GetUtcNow();
        var owner = await SignalMembers.ZoneAsync(session, zone, cancellationToken);
        return session.Configuration.Add(new AlertRule
        {
            Id = Guid.CreateVersion7(now),
            WorkspaceId = access.WorkspaceId,
            SiteId = siteId,
            TimeZone = owner.Id,
            CreatedAt = now,
        }).Entity;
    }

    private void Apply(AlertRule rule, AlertCondition condition, Guid[] recipients, bool isOtherWindow)
    {
        var now = clock.GetUtcNow();
        (rule.Metric, rule.EventName, rule.Test, rule.Threshold, rule.Unit) =
            (condition.Metric, condition.EventName, condition.Test, condition.Threshold, condition.Unit);
        rule.Recipients = recipients;
        rule.UpdatedAt = now;
        if (isOtherWindow)
        {
            StartFromNow(rule, now);
        }
    }

    private static void StartFromNow(AlertRule rule, DateTimeOffset now)
    {
        var current = AlertWindows.Containing(now, rule.Unit, TimeZoneInfo.FindSystemTimeZoneById(rule.TimeZone));
        rule.NextFrom = current.From;
        rule.DueAt = current.Until + AlertWindows.Grace;
    }

    private static Task<AlertRule?> FindAsync(TenantSession session, Guid siteId, Guid ruleId, CancellationToken cancellationToken) =>
        session.Configuration.AlertRules.FromSql($"select * from alert_rules where id = {ruleId} and site_id = {siteId} for update").SingleOrDefaultAsync(cancellationToken);

    private static SignalProblem Validate(WorkspaceAccess access, AlertCondition condition) =>
        !access.CanManageSites ? SignalProblem.NotAllowed
        : !condition.HasEvent ? SignalProblem.EventRequired
        : !condition.HasThreshold ? SignalProblem.ThresholdRequired
        : SignalProblem.None;
}
