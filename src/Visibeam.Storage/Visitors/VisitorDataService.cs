using System.Text.Json;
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
        if (await OpenAsync(access, siteId, cancellationToken) is not ({ } session, not null))
        {
            return null;
        }

        await using (session)
        {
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
            var ids = await rows.IdsAsync(AllSessions, distinctId.Trim());
            if (ids.Length == 0)
            {
                return VisitorProblem.NotFound;
            }

            var now = clock.GetUtcNow();
            session.Record(now, new(AuditAction.VisitorExported, site.Name));
            await using var json = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true });
            json.WriteStartObject();
            json.WriteString("site", site.Name);
            json.WriteString("visitor", distinctId.Trim());
            json.WriteString("exported_at", now);
            await WriteRowsAsync(session, json, "sessions", "site_id = $1 and id = any($2)", siteId, ids, cancellationToken);
            foreach (var table in await rows.TablesAsync())
            {
                await WriteRowsAsync(session, json, table.Name, table.Owned, siteId, ids, cancellationToken);
            }

            json.WriteEndObject();
            await json.FlushAsync(cancellationToken);
            await session.CommitAsync(cancellationToken);
            return VisitorProblem.None;
        }
    }

    public async Task<VisitorErasure> EraseAsync(WorkspaceAccess access, Guid siteId, string distinctId, CancellationToken cancellationToken)
    {
        var (sessionsErased, rowsErased) = (0L, 0L);
        while (true)
        {
            if (await OpenAsync(access, siteId, cancellationToken) is not ({ } session, { } site))
            {
                return new(0, 0, access.CanManageSites ? VisitorProblem.NotFound : VisitorProblem.NotAllowed);
            }

            await using (session)
            {
                if (site.MovedFrom is not null)
                {
                    return new(sessionsErased, rowsErased, VisitorProblem.Busy);
                }

                var rows = new VisitorRows(session, siteId, cancellationToken);
                var ids = await rows.IdsAsync(SomeSessions, distinctId.Trim());
                if (ids.Length == 0)
                {
                    return new(sessionsErased, rowsErased, sessionsErased == 0 ? VisitorProblem.NotFound : VisitorProblem.None);
                }

                var erased = await ErasePieceAsync(rows, ids);
                session.Record(clock.GetUtcNow(), new(AuditAction.VisitorErased, site.Name, null, $"{ids.Length} / {erased}"));
                await session.CommitAsync(cancellationToken);
                (sessionsErased, rowsErased) = (sessionsErased + ids.Length, rowsErased + erased);
                if (ids.Length < SessionsPerPiece)
                {
                    return new(sessionsErased, rowsErased, VisitorProblem.None);
                }
            }
        }
    }

    private static async Task<long> ErasePieceAsync(VisitorRows rows, Guid[] ids)
    {
        var issues = await rows.IdsAsync(Issues, ids);
        var erased = 0L;
        foreach (var table in (await rows.TablesAsync()).OrderBy(static table => table.Name == "visits"))
        {
            erased += await rows.ExecuteAsync($"delete from {table.Name} where {table.Owned}", ids);
        }

        await rows.ExecuteAsync(DeleteEmptyIssues, issues);
        return erased + await rows.ExecuteAsync("delete from sessions where site_id = $1 and id = any($2)", ids);
    }

    private static async Task WriteRowsAsync(
        TenantSession session, Utf8JsonWriter json, string table, string owned, Guid siteId, Guid[] ids, CancellationToken cancellationToken)
    {
        json.WriteStartArray(table);
        await using var command = session.Command($"select (to_jsonb({table}) - 'workspace_id' - 'site_id')::text from {table} where {owned}");
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = ids });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            json.WriteRawValue(reader.GetString(0));
            if (json.BytesPending > ushort.MaxValue)
            {
                await json.FlushAsync(cancellationToken);
            }
        }

        json.WriteEndArray();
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
