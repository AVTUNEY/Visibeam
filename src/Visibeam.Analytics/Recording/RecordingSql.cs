using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Sessions;

namespace Visibeam.Analytics.Recording;

internal static class RecordingSql
{
    private const int VisitorColumn = 9;

    private static readonly string _visit =
        $"""
        events.site_id = recordings.site_id and events.visit_id = recordings.visit_id and events.kind <> {ReportSql.CustomEvent}
                and events.occurred_at between recordings.started_at - interval '2 minutes' and recordings.ended_at
        """;

    public static string Columns { get; } =
        $"""
        recordings.visit_id, recordings.session_id, recordings.started_at, recordings.ended_at, recordings.moments::bigint,
            recordings.name, recordings.saved_at is not null,
            (select events.path from events where {_visit} order by events.occurred_at, events.id limit 1),
            (select count(*) from events where {_visit}),
            {VisitorSql.Columns("sessions")}
        """;

    public const string Sessions = "left join sessions on sessions.site_id = recordings.site_id and sessions.id = recordings.session_id";

    public static string Matching(ReportSql sql, string table) =>
        sql.Filters.Length == 0 ? "" : $" and {table}.visit_id in (select events.visit_id from events where {sql.Matching})";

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
        Pages = reader.GetInt64(8),
        Visitor = VisitorSql.Read(reader, VisitorColumn),
    };
}
