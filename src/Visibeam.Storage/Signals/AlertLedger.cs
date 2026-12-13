using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Signals;

public static class AlertLedger
{
    private const string Insert =
        """
        insert into alerts (id, workspace_id, site_id, rule_id, metric, event_name, test, threshold, unit, time_zone,
            window_from, window_until, value, typical, low, high, fired_at)
        select $1, workspace_id, site_id, id, metric, event_name, test, threshold, unit, time_zone, $3, $4, $5, $6, $7, $8, $9
        from alert_rules where id = $2
        on conflict (rule_id, window_from, window_until) do nothing
        """;

    public static async Task<AlertRule?> TakeAsync(TenantSession session, Guid ruleId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var rule = await session.Configuration.AlertRules
            .FromSql($"select * from alert_rules where id = {ruleId} and not is_paused and due_at <= {now} for update skip locked")
            .SingleOrDefaultAsync(cancellationToken);
        return rule is not null && await session.Configuration.Sites.AnyAsync(site => site.Id == rule.SiteId && site.ResetRequestedAt == null && site.MovedFrom == null, cancellationToken)
            ? rule
            : null;
    }

    public static async Task<bool> FireAsync(
        TenantSession session, AlertRule rule, DateRange window, double value, NormalRange? normal, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var command = session.Command(Insert);
        command.Parameters.Add(new() { Value = Guid.CreateVersion7(now) });
        command.Parameters.Add(new() { Value = rule.Id });
        command.Parameters.Add(new() { Value = window.From.UtcDateTime });
        command.Parameters.Add(new() { Value = window.Until.UtcDateTime });
        command.Parameters.Add(new() { Value = value });
        command.Parameters.Add(new NpgsqlParameter<double?> { TypedValue = normal?.Typical });
        command.Parameters.Add(new NpgsqlParameter<double?> { TypedValue = normal?.Low });
        command.Parameters.Add(new NpgsqlParameter<double?> { TypedValue = normal?.High });
        command.Parameters.Add(new() { Value = now.UtcDateTime });
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public static void Continue(AlertRule rule, DateRange next)
    {
        rule.NextFrom = next.From;
        rule.DueAt = next.Until + AlertWindows.Grace;
    }

    public static async Task<IReadOnlyList<Alert>> TakeUnsentAsync(TenantSession session, Guid ruleId, CancellationToken cancellationToken) =>
        await session.Configuration.Alerts
            .FromSql($"select * from alerts where rule_id = {ruleId} and notified_at is null order by window_from for update skip locked")
            .ToListAsync(cancellationToken);
}
