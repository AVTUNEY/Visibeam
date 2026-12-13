using Visibeam.Domain.Monitoring;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Monitoring;

public sealed class IssueService(TenantSessions sessions, TimeProvider clock)
{
    private const string Change =
        """
        update error_issues set status = $3, status_changed_at = $4, reopened_at = null
        where site_id = $1 and id = $2
        """;

    public async Task<IssueChange> SetStatusAsync(
        WorkspaceAccess access, Guid siteId, Guid issueId, IssueStatus status, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return IssueChange.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        await using var command = session.Command(Change);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = issueId });
        command.Parameters.Add(new() { Value = (short)status });
        command.Parameters.Add(new() { Value = clock.GetUtcNow().UtcDateTime });
        var changed = await command.ExecuteNonQueryAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
        return changed == 0 ? IssueChange.NotFound : IssueChange.Done;
    }
}
