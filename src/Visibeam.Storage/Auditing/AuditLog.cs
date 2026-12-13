using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Auditing;

public sealed class AuditLog(TenantSessions sessions, TimeProvider clock)
{
    public async Task RecordAsync(WorkspaceAccess access, AuditFact fact, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        session.Record(clock.GetUtcNow(), fact);
        await session.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditRow>?> ListAsync(WorkspaceAccess access, AuditFilter filter, int most, CancellationToken cancellationToken)
    {
        if (!access.Allows(WorkspaceRight.ViewAuditLog))
        {
            return null;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await AuditQuery.RunAsync(session.Configuration, access.WorkspaceId, access.Name, filter, most, cancellationToken);
    }
}
