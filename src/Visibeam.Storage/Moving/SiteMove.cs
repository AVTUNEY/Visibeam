using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Visibeam.Domain.Sites;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Moving;

public sealed partial class SiteMove(
    WebDataSource database, TenantSessions sessions, WorkspaceDirectory workspaces, WorkSignal<SiteMove> moves, TimeProvider clock, ILogger<SiteMove> logger)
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
        await using (var receiving = await sessions.OpenAsync(destination, cancellationToken))
        await using (var session = await sessions.OpenAsync(access, cancellationToken))
        {
            if (await session.Configuration.Sites.AsNoTracking().SingleOrDefaultAsync(item => item.Id == siteId, cancellationToken) is not { } site)
            {
                return MoveProblem.NotFound;
            }

            if (await CheckPlanAsync(receiving, site.Kind, now, cancellationToken) is var limit and not MoveProblem.None)
            {
                return limit;
            }

            if (!await BeginAsync(session, siteId, destination.WorkspaceId, now, cancellationToken))
            {
                return MoveProblem.Busy;
            }

            session.Record(now, new(AuditAction.SiteMovedAway, site.Name));
            var received = AuditWriter.Entry(destination.WorkspaceId, now, new(access.PersonId, access.PersonName), new(AuditAction.SiteReceived, site.Name));
            await session.ElsewhereAsync(destination.WorkspaceId, context => context.Add(received), cancellationToken);
            await session.CommitAsync(cancellationToken);
        }

        moves.Wake();
        return MoveProblem.None;
    }

    public Task RunAsync(CancellationToken cancellationToken) => RunAsync(MoveLimits.Standard, cancellationToken);

    public async Task RunAsync(MoveLimits limits, CancellationToken cancellationToken)
    {
        foreach (var (access, siteId) in await PendingAsync(cancellationToken))
        {
            try
            {
                await MoveAsync(access, siteId, limits, cancellationToken);
            }
            catch (Exception exception) when (StorageFaults.IsFault(exception))
            {
                SiteWaits(siteId, exception);
            }
        }
    }

    private static async Task<MoveProblem> CheckPlanAsync(TenantSession receiving, SiteKind kind, DateTimeOffset now, CancellationToken cancellationToken) =>
        await (kind == SiteKind.Website
            ? PlanLimits.CheckSiteAsync(receiving, now, cancellationToken)
            : PlanLimits.CheckPaymentAsync(receiving, now, cancellationToken)) switch
        {
            PlanProblem.None => MoveProblem.None,
            PlanProblem.PaymentOverdue => MoveProblem.PaymentOverdue,
            PlanProblem.LimitReached => MoveProblem.PlanLimitReached,
            _ => MoveProblem.NotAllowed,
        };

    private static async Task<bool> BeginAsync(
        TenantSession session, Guid siteId, Guid destinationId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var begin = session.Command("select begin_site_move($1, $2, $3)");
        begin.Parameters.Add(new() { Value = siteId });
        begin.Parameters.Add(new() { Value = destinationId });
        begin.Parameters.Add(new() { Value = now.UtcDateTime });
        return await begin.ExecuteScalarAsync(cancellationToken) is true;
    }

    private async Task MoveAsync(WorkspaceAccess access, Guid siteId, MoveLimits limits, CancellationToken cancellationToken)
    {
        var startedAt = clock.GetUtcNow();
        foreach (var part in await PartsAsync(cancellationToken))
        {
            await MovePartAsync(access, siteId, part, part == Visitors ? limits.SessionsPerPiece : limits.RowsPerPiece, cancellationToken);
        }

        await FinishAsync(access, siteId, startedAt - _graceForCollectors, cancellationToken);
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

    [LoggerMessage(2302, LogLevel.Warning, "The data of site {SiteId} could not be moved now. The next run continues.")]
    private partial void SiteWaits(Guid siteId, Exception exception);
}
