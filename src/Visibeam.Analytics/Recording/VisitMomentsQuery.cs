using Visibeam.Analytics.Querying;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class VisitMomentsQuery
{
    private const int Most = 500;

    private static readonly string _text =
        $"""
        select * from (
            select occurred_at, case when kind = {ReportSql.CustomEvent} then {(int)VisitMomentKind.Event} else {(int)VisitMomentKind.View} end,
                case when kind = {ReportSql.CustomEvent} then coalesce(name, '') else path end, null::uuid
            from events
            where site_id = $1 and visit_id = $2 and occurred_at >= $3 and occurred_at <= $4
            union all
            select occurred_at, {(int)VisitMomentKind.Error}, name || case when message = '' then '' else ': ' || message end, issue_id
            from error_occurrences
            where site_id = $1 and visit_id = $2 and occurred_at >= $3 and occurred_at <= $4
        ) as moments (at, kind, text, issue_id)
        order by at, kind, text
        limit {Most}
        """;

    public static async Task<IReadOnlyList<VisitMoment>> RunAsync(
        TenantSession session, Guid siteId, RecordingRow recording, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = session.Command(_text);
        foreach (var value in new object[] { siteId, recording.VisitId, (recording.FirstViewAt ?? recording.StartedAt).UtcDateTime, recording.EndedAt.UtcDateTime })
        {
            command.Parameters.Add(new() { Value = value });
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var moments = new List<VisitMoment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            moments.Add(new(
                reader.GetFieldValue<DateTimeOffset>(0),
                (VisitMomentKind)reader.GetInt32(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetGuid(3)));
        }

        return moments;
    }
}
