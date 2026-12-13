using Visibeam.Analytics.Querying;

namespace Visibeam.Analytics.Journeys;

internal static class JourneySql
{
    public static string Paths(JourneyRequest request, ReportSql sql)
    {
        var steps = sql.Add(request.Steps);
        var start = request.Start is { } first ? $" and steps[1] = {sql.Add(first.Code)}" : "";
        var end = request.End is { } last ? $" and steps[cardinality(steps)] = {sql.Add(last.Code)}" : "";
        var followed = request.Followed is { Step: { } step } place ? $" and steps[{sql.Add(place.Position)}] = {sql.Add(step.Code)}" : "";
        return $"""
            select row_number() over (order by count(*) desc, steps) as id, steps, count(*) as visits
            from (
                select visit_id, array_agg(step order by position) as steps
                from (
                    select visit_id, step, row_number() over (partition by visit_id order by occurred_at, id) as position
                    from (
                        select visit_id, occurred_at, id, step, lag(step) over (partition by visit_id order by occurred_at, id) as before
                        from (
                            select events.visit_id, events.occurred_at, events.id,
                                case when events.kind = {ReportSql.CustomEvent} then '{JourneyStep.EventPrefix}' || events.name else '{JourneyStep.PagePrefix}' || events.path end as step
                            from events
                            where {sql.Matching}
                        ) as action
                    ) as compared
                    where step is distinct from before
                ) as numbered
                where position <= {steps}
                group by visit_id
            ) as visit
            where true{start}{end}{followed}
            group by steps
            """;
    }

    public static string Picture(string paths) =>
        $"""
        with paths as materialized ({paths}),
        entries as (
            select paths.id, paths.visits, entry.position, entry.step
            from paths cross join lateral unnest(paths.steps) with ordinality as entry (step, position)),
        places as (
            select position, step, row_number() over (partition by position order by sum(visits) desc, step) as place
            from entries group by position, step),
        shown as (
            select entries.id, entries.visits, entries.position, case when places.place <= {JourneyRequest.PlacesPerColumn} then entries.step end as step
            from entries join places using (position, step))
        select 'total' as part, null::bigint as position, null::text as step, null::text as next, coalesce(sum(visits), 0)::bigint as visits, count(*) as paths, null::text[] as steps
        from paths
        union all
        select 'path', null, null, null, visits, id, steps from paths where id <= {JourneyRequest.MostPaths}
        union all
        select 'node', position, step, null, sum(visits)::bigint, null, null from shown group by position, step
        union all
        select 'link', earlier.position, earlier.step, later.step, sum(earlier.visits)::bigint, null, null
        from shown as earlier join shown as later on later.id = earlier.id and later.position = earlier.position + 1
        group by earlier.position, earlier.step, later.step
        order by part, position, visits desc, paths, step, next
        """;
}
