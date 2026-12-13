using Microsoft.Extensions.Logging;
using Npgsql;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Erasing;

public sealed partial class SiteErasure(WebDataSource database, TenantSessions sessions, TimeProvider clock, ILogger<SiteErasure> logger)
{
    private const string Pending = "select workspace_id, site_id from sites_to_erase()";
    private const string FinishReset = "update sites set data_from = reset_requested_at, reset_requested_at = null where id = $1 and reset_requested_at = $2";
    private const string FinishTrim = "update sites set trimmed_until = $2 where id = $1";
    private const string FinishDeletion = "delete from sites where id = $1 and deleted_at < $2";

    private const string DeletedWorkspaces = "select workspaces_to_remove()";
    private const string FinishWorkspace = "delete from workspaces where id = $1 and deleted_at < $2 and not exists (select from sites)";

    private static readonly TimeSpan _graceForCollectors = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan _longestPause = TimeSpan.FromSeconds(1);

    public Task RunAsync(CancellationToken cancellationToken) => RunAsync(ErasureLimits.Standard, cancellationToken);

    public async Task RunAsync(ErasureLimits limits, CancellationToken cancellationToken)
    {
        foreach (var (access, siteId) in await PendingAsync(cancellationToken))
        {
            try
            {
                if (await FindAsync(access, siteId, cancellationToken) is { } target)
                {
                    await EraseAsync(target, limits, cancellationToken);
                }
            }
            catch (Exception exception) when (StorageFaults.IsFault(exception))
            {
                SiteSkipped(siteId, exception);
            }
        }

        foreach (var access in await DeletedWorkspacesAsync(cancellationToken))
        {
            try
            {
                await FinishWorkspaceAsync(access, cancellationToken);
            }
            catch (Exception exception) when (StorageFaults.IsFault(exception))
            {
                WorkspaceSkipped(access.WorkspaceId, exception);
            }
        }
    }

    private async Task FinishWorkspaceAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        await using var mark = session.Command("update sites set deleted_at = $1 where deleted_at is null");
        mark.Parameters.Add(new() { Value = clock.GetUtcNow().UtcDateTime });
        await mark.ExecuteNonQueryAsync(cancellationToken);
        await using var usage = session.Command("delete from event_usage where workspace_id = $1 and not exists (select from sites)");
        usage.Parameters.Add(new() { Value = access.WorkspaceId });
        await usage.ExecuteNonQueryAsync(cancellationToken);
        await using var finish = session.Command(FinishWorkspace);
        finish.Parameters.Add(new() { Value = access.WorkspaceId });
        finish.Parameters.Add(new() { Value = (clock.GetUtcNow() - _graceForCollectors).UtcDateTime });
        await finish.ExecuteNonQueryAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<WorkspaceAccess>> DeletedWorkspacesAsync(CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand(DeletedWorkspaces);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var deleted = new List<WorkspaceAccess>();
        while (await reader.ReadAsync(cancellationToken))
        {
            deleted.Add(new(reader.GetGuid(0), "", "", WorkspaceRole.Owner));
        }

        return deleted;
    }

    internal async Task EraseAsync(ErasureTarget target, ErasureLimits limits, CancellationToken cancellationToken)
    {
        foreach (var table in ErasureSteps.EventTables)
        {
            var hasMore = true;
            while (hasMore)
            {
                hasMore = await InPieceAsync(target, piece => ErasureSteps.EraseRowsAsync(piece, table, limits.RowsPerPiece), cancellationToken);
            }
        }

        while (await InPieceAsync(target, piece => ErasureSteps.EraseRecordingsAsync(piece, limits.RecordingsPerPiece), cancellationToken))
        {
            continue;
        }

        await WalkAsync(target, (piece, after) => ErasureSteps.EraseSessionsAsync(piece, after, limits.SessionsPerPiece), cancellationToken);
        await WalkAsync(target, (piece, after) => ErasureSteps.EraseIssuesAsync(piece, after, limits.SessionsPerPiece), cancellationToken);
        if (target.KeptFrom is null)
        {
            await WalkAsync(target, (piece, after) => ErasureSteps.EraseReceiptsAsync(piece, after, limits.RowsPerPiece), cancellationToken);
        }

        await InPieceAsync(target, FinishAsync, cancellationToken);
    }

    private async Task WalkAsync(ErasureTarget target, Func<ErasurePiece, Guid, Task<Guid?>> step, CancellationToken cancellationToken)
    {
        Guid? after = Guid.Empty;
        while (after is { } last)
        {
            after = await InPieceAsync(target, piece => step(piece, last), cancellationToken);
        }
    }

    internal async Task<T?> InPieceAsync<T>(ErasureTarget target, Func<ErasurePiece, Task<T>> step, CancellationToken cancellationToken)
    {
        var startedAt = clock.GetTimestamp();
        T result;
        await using (var session = await sessions.OpenAsync(target.Access, cancellationToken))
        {
            var piece = new ErasurePiece(session, target, cancellationToken);
            if (!await piece.TryLockAsync())
            {
                return default;
            }

            result = await step(piece);
            await session.CommitAsync(cancellationToken);
        }

        var spent = clock.GetElapsedTime(startedAt);
        await Task.Delay(spent < _longestPause ? spent : _longestPause, clock, cancellationToken);
        return result;
    }

    private async Task<bool> FinishAsync(ErasurePiece piece)
    {
        await piece.ExecuteAsync("delete from recording_usage where site_id = $1 and day <= $2::timestamptz::date");
        if (piece.Target.KeptFrom is not null)
        {
            await piece.ExecuteAsync(FinishTrim);
            return true;
        }

        if (piece.Target.DeletedAt is null)
        {
            await piece.ExecuteAsync(FinishReset);
            return true;
        }

        if (clock.GetUtcNow() - piece.Target.DeletedAt.Value >= _graceForCollectors)
        {
            await piece.ExecuteAsync(FinishDeletion);
        }

        return true;
    }

    private async Task<IReadOnlyList<(WorkspaceAccess Access, Guid SiteId)>> PendingAsync(CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand(Pending);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var pending = new List<(WorkspaceAccess, Guid)>();
        while (await reader.ReadAsync(cancellationToken))
        {
            pending.Add((new(reader.GetGuid(0), "", "", WorkspaceRole.Owner), reader.GetGuid(1)));
        }

        return pending;
    }

    private async Task<ErasureTarget?> FindAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        await using var command = session.Command("select reset_requested_at, deleted_at from sites where id = $1");
        command.Parameters.Add(new() { Value = siteId });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) && Moment(reader, 0) is var reset && Moment(reader, 1) is var deleted && (reset ?? deleted) is not null
            ? new(access, siteId, reset, deleted)
            : null;
    }

    [LoggerMessage(2202, LogLevel.Warning, "The data of site {SiteId} could not be removed now. The next run continues.")]
    private partial void SiteSkipped(Guid siteId, Exception exception);

    [LoggerMessage(2203, LogLevel.Warning, "The deleted workspace {WorkspaceId} could not be removed now. The next run continues.")]
    private partial void WorkspaceSkipped(Guid workspaceId, Exception exception);

    private static DateTime? Moment(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetDateTime(column);
}
