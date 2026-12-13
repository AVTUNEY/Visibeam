using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Sessions;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

internal static class RecordingSql
{
    private const int VisitorColumn = 10;

    private const string Visit =
        "events.site_id = recordings.site_id and events.visit_id = recordings.visit_id";

    public static string Columns { get; } =
        $"""
        recordings.visit_id, recordings.session_id, recordings.started_at, recordings.ended_at, recordings.moments::bigint,
            recordings.name, recordings.saved_at is not null,
            first_view.path, first_view.occurred_at,
            (select count(*) from events where {Visit} and events.kind <> {ReportSql.CustomEvent}
                and events.occurred_at between first_view.occurred_at and recordings.ended_at),
            {VisitorSql.Columns("sessions")}
        """;

    public const string Joins =
        $"""
        left join sessions on sessions.site_id = recordings.site_id and sessions.id = recordings.session_id
        left join lateral (
            select events.path, events.occurred_at from events
            where {Visit} and events.occurred_at between recordings.started_at - interval '12 hours' and recordings.ended_at
                and events.id = (
                    select chunks.page_id from recording_chunks as chunks
                    where chunks.site_id = recordings.site_id and chunks.visit_id = recordings.visit_id
                    order by chunks.started_at, chunks.number limit 1)
        ) as first_view on true
        """;

    public static string Matching(ReportSql sql, string table) =>
        sql.Filters.Length == 0 ? "" : $" and {table}.visit_id in (select events.visit_id from events where {sql.Matching})";

    public static async Task<IReadOnlyList<RecordingRow>> RowsAsync(
        TenantSession session, string sql, object[] values, CancellationToken cancellationToken)
    {
        await using var command = session.Command(sql);
        foreach (var value in values)
        {
            command.Parameters.Add(new() { Value = value });
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<RecordingRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(Read(reader));
        }

        return rows;
    }

    public static RecordingRow Read(NpgsqlDataReader reader) => new()
    {
        VisitId = reader.GetGuid(0),
        SessionId = reader.GetGuid(1),
        StartedAt = reader.GetFieldValue<DateTimeOffset>(2),
        EndedAt = reader.GetFieldValue<DateTimeOffset>(3),
        Moments = reader.GetInt64(4),
        Name = reader.IsDBNull(5) ? null : reader.GetString(5),
        IsSaved = reader.GetBoolean(6),
        FirstPath = reader.IsDBNull(7) ? null : reader.GetString(7),
        FirstViewAt = reader.IsDBNull(8) ? null : reader.GetFieldValue<DateTimeOffset>(8),
        Pages = reader.GetInt64(9),
        Visitor = VisitorSql.Read(reader, VisitorColumn),
    };
}
