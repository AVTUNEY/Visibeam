using Npgsql;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Alerts;

public static class WindowQuery
{
    private const string Windows = "unnest($2::timestamptz[], $3::timestamptz[]) with ordinality as period (starts_at, ends_at, position)";
    private const string Inside = "events.site_id = $1 and events.occurred_at >= period.starts_at and events.occurred_at < period.ends_at";

    private static readonly string _headline =
        $"""
        select position, {HeadlineSql.Totals(FilterSet.None)}
        from (
            select period.position, events.session_id, events.visit_id,
                {HeadlineSql.OfVisit}
            from {Windows} join events on {Inside}
            group by period.position, events.session_id, events.visit_id
        ) as visit
        where {HeadlineSql.VisitCounts}
        group by position
        """;

    private static readonly string _event =
        $"""
        select period.position, count(*)
        from {Windows} join events on {Inside} and events.kind = {ReportSql.CustomEvent} and events.name = $4
        group by period.position
        """;

    public static async Task<IReadOnlyList<WindowNumbers>> RunAsync(
        TenantSession session, Guid siteId, IReadOnlyList<DateRange> windows, string? eventName, CancellationToken cancellationToken)
    {
        await using var command = session.Command(eventName is null ? _headline : _event);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = windows.Select(static window => window.From.UtcDateTime).ToArray() });
        command.Parameters.Add(new() { Value = windows.Select(static window => window.Until.UtcDateTime).ToArray() });
        if (eventName is not null)
        {
            command.Parameters.Add(new() { Value = eventName });
        }

        var numbers = Enumerable.Repeat(WindowNumbers.None, windows.Count).ToArray();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            numbers[reader.GetInt64(0) - 1] = eventName is null ? Headline(reader) : WindowNumbers.None with { Events = reader.GetInt64(1) };
        }

        return numbers;
    }

    private static WindowNumbers Headline(NpgsqlDataReader reader)
    {
        var headline = HeadlineSql.Read(reader, 1);
        return new(headline.Visitors, headline.Visits, headline.Views, headline.Bounces, 0);
    }
}
