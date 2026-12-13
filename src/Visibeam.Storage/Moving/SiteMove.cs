using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Moving;

public sealed class SiteMove(
    WebDataSource database, TenantSessions sessions, WorkspaceDirectory workspaces, WorkSignal<SiteMove> moves, TimeProvider clock)
{
    private const string Pending = "select workspace_id, site_id from sites_to_move()";
    private const string Parts = "select name from site_tables() where not is_configuration order by name = 'sessions', name";
    private const string Finish = "update sites set moved_from = null, moved_at = null where id = $1 and moved_at < $2";
    private const string Visitors = "sessions";

    private static readonly TimeSpan _graceForCollectors = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan _longestPause = TimeSpan.FromSeconds(1);

    public async Task<IReadOnlyList<WorkspaceAccess>> DestinationsAsync(WorkspaceAccess access, CancellationToken cancellationToken) =>
        access.PersonId is { } personId && access.Allows(WorkspaceRight.MoveSites)
            ? [.. (await workspaces.ForPersonAsync(personId, cancellationToken)).Where(item => item.WorkspaceId != access.WorkspaceId && item.CanManageSites)]
            : [];

    public async Task<MoveProblem> RequestAsync(WorkspaceAccess access, Guid siteId, Guid destinationId, CancellationToken cancellationToken)
    {
        if (!access.Allows(WorkspaceRight.MoveSites)
            || (await DestinationsAsync(access, cancellationToken)).FirstOrDefault(item => item.WorkspaceId == destinationId) is not { } destination)
        {
            return MoveProblem.NotAllowed;
        }

        var now = SiteService.ToStoredPrecision(clock.GetUtcNow());
        Site site;
        await using (var session = await sessions.OpenAsync(access, cancellationToken))
        {
            if (await session.Configuration.Sites.AsNoTracking().SingleOrDefaultAsync(item => item.Id == siteId, cancellationToken) is not { } found)
            {
                return MoveProblem.NotFound;
            }

            site = found;
            await using var begin = session.Command("select begin_site_move($1, $2, $3)");
            begin.Parameters.Add(new() { Value = siteId });
            begin.Parameters.Add(new() { Value = destination.WorkspaceId });
            begin.Parameters.Add(new() { Value = now.UtcDateTime });
            if (await begin.ExecuteScalarAsync(cancellationToken) is not true)
            {
                return MoveProblem.Busy;
            }

            session.Record(now, new(AuditAction.SiteMovedAway, site.Name));
            await session.CommitAsync(cancellationToken);
        }

        await using var receiving = await sessions.OpenAsync(destination, cancellationToken);
        receiving.Record(now, new(AuditAction.SiteReceived, site.Name));
        await receiving.CommitAsync(cancellationToken);
        moves.Wake();
        return MoveProblem.None;
    }

    public Task RunAsync(CancellationToken cancellationToken) => RunAsync(MoveLimits.Standard, cancellationToken);

    public async Task RunAsync(MoveLimits limits, CancellationToken cancellationToken)
    {
        foreach (var (access, siteId) in await PendingAsync(cancellationToken))
        {
            var startedAt = clock.GetUtcNow();
            foreach (var part in await PartsAsync(cancellationToken))
            {
                await MovePartAsync(access, siteId, part, part == Visitors ? limits.SessionsPerPiece : limits.RowsPerPiece, cancellationToken);
            }

            await FinishAsync(access, siteId, startedAt - _graceForCollectors, cancellationToken);
        }
    }

    private async Task MovePartAsync(WorkspaceAccess access, Guid siteId, string part, int rows, CancellationToken cancellationToken)
    {
        string? after = null;
        do
        {
            var startedAt = clock.GetTimestamp();
            await using (var session = await sessions.OpenAsync(access, cancellationToken))
            {
                await using var command = session.Command("select move_site_piece($1, $2, $3, $4)");
                command.Parameters.Add(new() { Value = siteId });
                command.Parameters.Add(new() { Value = part });
                command.Parameters.Add(new NpgsqlParameter<string?> { TypedValue = after });
                command.Parameters.Add(new() { Value = rows });
                after = await command.ExecuteScalarAsync(cancellationToken) as string;
                await session.CommitAsync(cancellationToken);
            }

            var spent = clock.GetElapsedTime(startedAt);
            await Task.Delay(spent < _longestPause ? spent : _longestPause, clock, cancellationToken);
        }
        while (after is not null);
    }

    private async Task FinishAsync(WorkspaceAccess access, Guid siteId, DateTimeOffset latestStart, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        await using var command = session.Command(Finish);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = latestStart.UtcDateTime });
        await command.ExecuteNonQueryAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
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

    private async Task<IReadOnlyList<string>> PartsAsync(CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand(Parts);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var parts = new List<string>();
        while (await reader.ReadAsync(cancellationToken))
        {
            parts.Add(reader.GetString(0));
        }

        return parts;
    }
}
