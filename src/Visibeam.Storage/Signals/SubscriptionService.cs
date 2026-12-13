using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Signals;

public sealed class SubscriptionService(WebDataSource database, TenantSessions sessions)
{
    private byte[]? _key;

    public async Task<string> TokenAsync(Subscription subscription, CancellationToken cancellationToken) =>
        SubscriptionTokens.Create(subscription, await KeyAsync(cancellationToken));

    public async Task<SubscriptionState?> FindAsync(string token, CancellationToken cancellationToken) =>
        await OpenAsync(token, static (_, _) => false, cancellationToken);

    public async Task<bool> EndAsync(string token, CancellationToken cancellationToken) =>
        await OpenAsync(token, static (recipients, personId) => recipients.Contains(personId), cancellationToken) is not null;

    private async Task<SubscriptionState?> OpenAsync(string token, Func<Guid[], Guid, bool> ends, CancellationToken cancellationToken)
    {
        if (SubscriptionTokens.Read(token, await KeyAsync(cancellationToken)) is not { } subscription
            || await WorkspaceOfAsync(subscription.ItemId, cancellationToken) is not { } workspaceId
            || await SignalDirectory.OpenAsync(sessions, workspaceId, cancellationToken) is not { } access)
        {
            return null;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await ItemAsync(session, subscription, cancellationToken) is not var (siteId, recipients, change)
            || await session.Configuration.Sites.SingleOrDefaultAsync(site => site.Id == siteId, cancellationToken) is not { } site)
        {
            return null;
        }

        if (ends(recipients, subscription.PersonId))
        {
            change([.. recipients.Where(person => person != subscription.PersonId)]);
            await session.CommitAsync(cancellationToken);
            return new(subscription.Kind, site.Name, false);
        }

        return new(subscription.Kind, site.Name, recipients.Contains(subscription.PersonId));
    }

    private static async Task<(Guid SiteId, Guid[] Recipients, Action<Guid[]> Change)?> ItemAsync(
        TenantSession session, Subscription subscription, CancellationToken cancellationToken)
    {
        if (subscription.Kind == SubscriptionKind.Alert)
        {
            var rule = await session.Configuration.AlertRules
                .FromSql($"select * from alert_rules where id = {subscription.ItemId} for update").SingleOrDefaultAsync(cancellationToken);
            return rule is null ? null : (rule.SiteId, rule.Recipients, left => rule.Recipients = left);
        }

        var schedule = await session.Configuration.ReportSchedules
            .FromSql($"select * from report_schedules where id = {subscription.ItemId} for update").SingleOrDefaultAsync(cancellationToken);
        return schedule is null ? null : (schedule.SiteId, schedule.Recipients, left => schedule.Recipients = left);
    }

    private async Task<Guid?> WorkspaceOfAsync(Guid itemId, CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand("select subscribed_workspace($1)");
        command.Parameters.Add(new() { Value = itemId });
        return await command.ExecuteScalarAsync(cancellationToken) as Guid?;
    }

    private async Task<byte[]> KeyAsync(CancellationToken cancellationToken)
    {
        if (_key is null)
        {
            await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
            _key = await session.Context.Installations.AsNoTracking().Select(static item => item.SigningKey).SingleAsync(cancellationToken);
        }

        return _key;
    }
}
