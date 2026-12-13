using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Visitors;

public sealed class VisitorDataService(TenantSessions sessions, TimeProvider clock)
{
    private const int SessionsPerPiece = 200;

    private const string AllSessions = "select id from sessions where site_id = $1 and distinct_id = $2 order by id";
    private const string SomeSessions = "select id from sessions where site_id = $1 and distinct_id = $2 order by id limit 200 for update";
    private const string Issues = "select distinct issue_id from error_occurrences where site_id = $1 and session_id = any($2)";

    private const string DeleteEmptyIssues =
        """
        delete from error_issues where site_id = $1 and id = any($2) and not exists (
            select from error_occurrences where error_occurrences.site_id = $1 and error_occurrences.issue_id = error_issues.id)
        """;

    private const string Times = "select min(first_seen_at), max(last_seen_at) from sessions where site_id = $1 and id = any($2)";

    public async Task<VisitorSummary?> FindAsync(WorkspaceAccess access, Guid siteId, string distinctId, CancellationToken cancellationToken)
    {
        if (await OpenAsync(access, siteId, cancellationToken) is not ({ } session, { } site))
        {
            return null;
        }

        await using (session)
        {
            if (site.MovedFrom is not null)
            {
                return null;
            }

            var rows = new VisitorRows(session, siteId, cancellationToken);
            var ids = await rows.IdsAsync(AllSessions, distinctId.Trim());
            await using var command = session.Command(Times);
            command.Parameters.Add(new() { Value = siteId });
            command.Parameters.Add(new() { Value = ids });
            var (first, last) = await SeenAsync(command, cancellationToken);
            const string owned = "site_id = $1 and session_id = any($2)";
            return new(ids.Length, await rows.CountAsync($"visits where {owned}", ids), await rows.CountAsync($"events where {owned}", ids), first, last);
        }
    }

    public async Task<VisitorProblem> ExportAsync(
        WorkspaceAccess access, Guid siteId, string distinctId, Stream output, CancellationToken cancellationToken)
    {
        if (await OpenAsync(access, siteId, cancellationToken) is not ({ } session, { } site))
        {
            return access.CanManageSites ? VisitorProblem.NotFound : VisitorProblem.NotAllowed;
        }

        await using (session)
        {
            if (site.MovedFrom is not null)
            {
                return VisitorProblem.Busy;
            }

            var rows = new VisitorRows(session, siteId, cancellationToken);
            var tables = await rows.LockTablesAsync(VisitorRows.ForReading);
            var ids = await rows.IdsAsync(AllSessions, distinctId.Trim());
            if (ids.Length == 0)
            {
                return VisitorProblem.NotFound;
            }

            var now = clock.GetUtcNow();
            session.Record(now, new(AuditAction.VisitorExported, site.Name));
            await new VisitorFile(session, siteId, ids, output, cancellationToken).WriteAsync(site.Name, distinctId.Trim(), now, tables);
            await session.CommitAsync(cancellationToken);
            return VisitorProblem.None;
        }
    }

    public async Task<VisitorErasure> EraseAsync(WorkspaceAccess access, Guid siteId, string distinctId, CancellationToken cancellationToken)
    {
        var total = new VisitorErasure(0, 0, VisitorProblem.None);
        while (true)
        {
            var piece = await EraseOnceAsync(access, siteId, distinctId.Trim(), cancellationToken);
            if (piece.Problem != VisitorProblem.None)
            {
                return piece.Problem == VisitorProblem.NotFound && total.Sessions > 0 ? total : total with { Problem = piece.Problem };
            }

            total = new(total.Sessions + piece.Sessions, total.Rows + piece.Rows, VisitorProblem.None);
            if (piece.Sessions < SessionsPerPiece)
            {
                return total;
            }
        }
    }

    private async Task<VisitorErasure> EraseOnceAsync(WorkspaceAccess access, Guid siteId, string distinctId, CancellationToken cancellationToken)
    {
        if (await OpenAsync(access, siteId, cancellationToken) is not ({ } session, { } site))
        {
            return new(0, 0, access.CanManageSites ? VisitorProblem.NotFound : VisitorProblem.NotAllowed);
        }

        await using (session)
        {
            if (site.MovedFrom is not null)
            {
                return new(0, 0, VisitorProblem.Busy);
            }

            var rows = new VisitorRows(session, siteId, cancellationToken);
            var tables = await rows.LockTablesAsync(VisitorRows.ForErasing);
            var ids = await rows.IdsAsync(SomeSessions, distinctId);
            if (ids.Length == 0)
            {
                return new(0, 0, VisitorProblem.NotFound);
            }

            var erased = await ErasePieceAsync(rows, tables, ids);
            session.Record(clock.GetUtcNow(), new(AuditAction.VisitorErased, site.Name, null, $"{erased}"));
            await session.CommitAsync(cancellationToken);
            return new(ids.Length, erased, VisitorProblem.None);
        }
    }

    private static async Task<long> ErasePieceAsync(VisitorRows rows, IReadOnlyList<VisitorTable> tables, Guid[] ids)
    {
        var issues = await rows.IdsAsync(Issues, ids);
        var erased = 0L;
        foreach (var table in tables.OrderBy(static table => table.Name == "visits").ThenBy(static table => table.HasSession))
        {
            erased += await rows.ExecuteAsync($"delete from {table.Name} where {table.Owned}", ids);
        }

        await rows.ExecuteAsync(DeleteEmptyIssues, issues);
        return erased + await rows.ExecuteAsync("delete from sessions where site_id = $1 and id = any($2)", ids);
    }

    private static async Task<(DateTimeOffset? First, DateTimeOffset? Last)> SeenAsync(Npgsql.NpgsqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) && !reader.IsDBNull(0)
            ? (reader.GetFieldValue<DateTimeOffset>(0), reader.GetFieldValue<DateTimeOffset>(1))
            : (null, null);
    }

    private async Task<(TenantSession Session, Site Site)?> OpenAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return null;
        }

        var session = await sessions.OpenAsync(access, cancellationToken);
        if (await session.Configuration.Sites.AsNoTracking().SingleOrDefaultAsync(item => item.Id == siteId, cancellationToken) is { } site)
        {
            return (session, site);
        }

        await session.DisposeAsync();
        return null;
    }
}
