using Visibeam.Domain.Recording;
using Visibeam.Domain.Text;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Recording;

public sealed class RecordingService(TenantSessions sessions, TimeProvider clock)
{
    private const string Save = "update recordings set name = $3, saved_at = coalesce(saved_at, $4) where site_id = $1 and visit_id = $2";
    private const string Release = "update recordings set name = null, saved_at = null where site_id = $1 and visit_id = $2";
    private const string Delete = "delete from recordings where site_id = $1 and visit_id = $2";

    public Task<RecordingChange> SaveAsync(WorkspaceAccess access, Guid siteId, Guid visitId, string name, CancellationToken cancellationToken) =>
        name.Trim() is { Length: > 0 and <= RecorderLimits.LongestName } trimmed
            ? ChangeAsync(access, Save, [siteId, visitId, SafeText.Clean(trimmed, RecorderLimits.LongestName)!, clock.GetUtcNow().UtcDateTime], cancellationToken)
            : Task.FromResult(access.CanManageSites ? RecordingChange.InvalidName : RecordingChange.NotAllowed);

    public Task<RecordingChange> ReleaseAsync(WorkspaceAccess access, Guid siteId, Guid visitId, CancellationToken cancellationToken) =>
        ChangeAsync(access, Release, [siteId, visitId], cancellationToken);

    public Task<RecordingChange> DeleteAsync(WorkspaceAccess access, Guid siteId, Guid visitId, CancellationToken cancellationToken) =>
        ChangeAsync(access, Delete, [siteId, visitId], cancellationToken);

    private async Task<RecordingChange> ChangeAsync(WorkspaceAccess access, string sql, object[] values, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return RecordingChange.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        await using var command = session.Command(sql);
        foreach (var value in values)
        {
            command.Parameters.Add(new() { Value = value });
        }

        var changed = await command.ExecuteNonQueryAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
        return changed == 0 ? RecordingChange.NotFound : RecordingChange.Done;
    }
}
