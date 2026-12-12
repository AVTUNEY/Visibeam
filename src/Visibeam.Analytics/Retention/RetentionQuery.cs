using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Retention;

public static class RetentionQuery
{
    public const int LastDay = 31;

    public static async Task<IReadOnlyList<RetentionDay>> RunAsync(TenantSession session, ReportScope scope, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            with firsts as (
                select events.session_id, min(events.occurred_at) as first_at, (min(events.occurred_at) at time zone {sql.Zone})::date as first_day
                from events
                where {sql.Matching}
                group by events.session_id),
            days as (
                select distinct firsts.session_id, firsts.first_day, (events.occurred_at at time zone {sql.Zone})::date - firsts.first_day as later
                from events
                join firsts on firsts.session_id = events.session_id
                where {sql.InRange} and events.occurred_at >= firsts.first_at)
            select first_day, later, count(*)
            from days
            where later <= {LastDay}
            group by 1, 2
            order by 1, 2
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var days = new SortedDictionary<DateOnly, Dictionary<int, long>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var day = reader.GetFieldValue<DateOnly>(0);
            days.TryAdd(day, []);
            days[day][reader.GetInt32(1)] = reader.GetInt64(2);
        }

        return [.. days.Select(static day => new RetentionDay(day.Key, day.Value[0], day.Value))];
    }
}
