using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Plans;

public sealed class UsageNotices(WebDataSource database, TenantSessions sessions, TimeProvider clock)
{
    private const string Due = "select workspace_id, level from usage_to_notify($1)";

    private const string Take =
        """
        insert into usage_notices (workspace_id, month, level, sent_at)
        values ($1, date_trunc('month', $3 at time zone 'UTC')::date, $2, $3)
        on conflict do nothing
        """;

    public async Task SendDueAsync(Func<UsageNotice, CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        foreach (var (workspaceId, level) in await DueAsync(cancellationToken))
        {
            await SendAsync(workspaceId, level, send, cancellationToken);
        }
    }

    private async Task SendAsync(Guid workspaceId, short level, Func<UsageNotice, CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        if (await SignalDirectory.OpenAsync(sessions, workspaceId, cancellationToken) is not { } access)
        {
            return;
        }

        var now = clock.GetUtcNow();
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        await using var take = session.Command(Take);
        take.Parameters.Add(new() { Value = workspaceId });
        take.Parameters.Add(new() { Value = level });
        take.Parameters.Add(new() { Value = now.UtcDateTime });
        if (await take.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            return;
        }

        var owners = await session.Configuration.Memberships
            .Where(static member => member.Role == WorkspaceRole.Owner).Select(static member => member.PersonId).ToArrayAsync(cancellationToken);
        var members = await SignalMembers.OfAsync(session, owners, cancellationToken);
        var plan = (await PlanLimits.ReadAsync(session, cancellationToken)).Plan;
        var usage = await PlanService.UsageAsync(session, now, cancellationToken);
        await send(new(access, members, plan, usage, level == 1 ? UsageLevel.Near : UsageLevel.Reached), cancellationToken);
        await session.CommitAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<(Guid WorkspaceId, short Level)>> DueAsync(CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand(Due);
        command.Parameters.Add(new() { Value = clock.GetUtcNow().UtcDateTime });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var due = new List<(Guid, short)>();
        while (await reader.ReadAsync(cancellationToken))
        {
            due.Add((reader.GetGuid(0), reader.GetInt16(1)));
        }

        return due;
    }
}
