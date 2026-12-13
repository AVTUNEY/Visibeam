using System.Runtime.CompilerServices;
using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Events;

public static class EventLogQuery
{
    public const int MostRows = 10_000;

    public static async Task<EventLog> RunAsync(TenantSession session, ReportScope scope, EventLogRequest request, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var counted = await CountAsync(session, scope, request, cancellationToken);
        var total = Math.Min(counted, MostRows);
        var rows = total == 0 ? [] : await RowsAsync(session, scope, request, request.Page.Within(total), cancellationToken);
        return new(rows, total, counted > MostRows);
    }

    private static async Task<long> CountAsync(TenantSession session, ReportScope scope, EventLogRequest request, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session, $"select count(*) from (select 1 from events where {sql.Matching}{Wanted(request, sql)} limit {sql.Add(MostRows + 1)}) as found");
        return (long)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    public static async IAsyncEnumerable<EventLogRow> StreamAsync(
        TenantSession session, ReportScope scope, EventLogRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, request, page: null);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            yield return Row(reader);
        }
    }

    private static async Task<IReadOnlyList<EventLogRow>> RowsAsync(
        TenantSession session, ReportScope scope, EventLogRequest request, PageRequest page, CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, request, page);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<EventLogRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(Row(reader));
        }

        return rows;
    }

    private static NpgsqlCommand Command(TenantSession session, ReportScope scope, EventLogRequest request, PageRequest? page)
    {
        session.RefuseShares();
        var sql = ReportSql.For(scope);
        var part = page is { } shown ? $"limit {sql.Add(shown.Size)} offset {sql.Add(shown.Skip)}" : "";
        return sql.Command(
            session,
            $"""
            with page as (
                select events.id, events.session_id, events.occurred_at, events.name, events.path, events.country, events.city, events.browser, events.device
                from events
                where {sql.Matching}{Wanted(request, sql)}
                order by events.occurred_at desc, events.id desc
                {part})
            select page.*, (
                select count(*) from event_properties as property
                where property.site_id = {sql.Site} and property.occurred_at = page.occurred_at and property.event_id = page.id)
            from page
            order by page.occurred_at desc, page.id desc
            """);
    }

    private static string Wanted(EventLogRequest request, ReportSql sql)
    {
        var kind = request switch
        {
            { Name: { } name } => $" and {EventSql.Custom(name, sql)}",
            { Kind: EventLogKind.Events } => $" and {EventSql.Custom(null, sql)}",
            { Kind: EventLogKind.Views } => $" and events.kind <> {ReportSql.CustomEvent}",
            _ => "",
        };
        return string.IsNullOrWhiteSpace(request.Search)
            ? kind
            : $"{kind} and (case when events.kind = {ReportSql.CustomEvent} then events.name else events.path end) ilike any({sql.Add(TextSql.Patterns([request.Search.Trim()]))})";
    }

    private static EventLogRow Row(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetGuid(1),
        reader.GetFieldValue<DateTimeOffset>(2),
        Text(reader, 3),
        reader.GetString(4),
        Text(reader, 5),
        Text(reader, 6),
        Text(reader, 7),
        Text(reader, 8),
        reader.GetInt64(9));

    private static string? Text(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetString(column);
}
