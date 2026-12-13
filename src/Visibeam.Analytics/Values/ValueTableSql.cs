using Npgsql;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Values;

internal sealed class ValueTableSql(ReportSql sql, ValueSelection selection)
{
    private readonly bool _hasCountry =
        selection.Fields.Any(static field => field is FilterField.Region or FilterField.City) && !selection.Fields.Contains(FilterField.Country);

    public int FirstNumber => Positions.Count() + 2;

    public string Keys => string.Join(", ", [.. Positions.Select(static position => $"value{position}"), "country"]);

    private IEnumerable<int> Positions => Enumerable.Range(0, selection.Fields.Count);

    public string Numbers(ReportSql part, FilterSet filters)
    {
        var dimensions = selection.Fields.Select((field, position) => DimensionSql.For(field, part, position)).ToArray();
        var values = string.Join(", ", dimensions.Select(static (dimension, position) => $"{dimension.Value} as value{position}"));
        var empties = selection.KeepsEmpty ? "" : string.Concat(dimensions.Select(static dimension => $" and {dimension.Value} <> ''"));
        var blank = selection.NeedsAnyValue ? $" and ({string.Join(" or ", dimensions.Select(static dimension => $"{dimension.Value} <> ''"))})" : "";
        return $"""
            select {Keys}, {HeadlineSql.Totals(filters)}
            from (
                select {values}, {(_hasCountry ? "coalesce(events.country, '')" : "''::text")} as country,
                    events.session_id, events.visit_id,
                    {HeadlineSql.OfVisit}
                from events {string.Join('\n', dimensions.Select(static dimension => dimension.Join))}
                where {part.Matching}{empties}{blank}
                group by {string.Join(", ", Enumerable.Range(1, dimensions.Length + 1))}, events.session_id, events.visit_id
            ) as visit
            where {HeadlineSql.VisitCounts}
            group by {Keys}
            """;
    }

    public string Page(string counted, string columns, string order)
    {
        var limit = selection.Limit is { } most ? $"limit {sql.Add(most)} offset {sql.Add(selection.Offset)}" : "";
        var sorting = $"{order}, {Keys}";
        return $"""
            {counted},
            named as (
                select counted.*, {string.Join(", ", Positions.Select(Label))}
                from counted {string.Join('\n', Positions.Select(NamesOf))}
                {Searching()})
            select total.size, {Keys}, {columns}
            from (select count(*) from named) as total (size)
            left join (select * from named order by {sorting} {limit}) as shown on true
            order by {sorting}
            """;
    }

    public ValueKey Read(NpgsqlDataReader reader)
    {
        var country = reader.GetString(FirstNumber - 1);
        return new([.. Positions.Select(position => reader.GetString(position + 1))], country.Length == 0 ? null : country);
    }

    private string Label(int position) => HasNames(position) ? $"coalesce(name{position}.label, value{position}) as label{position}" : $"value{position} as label{position}";

    private string NamesOf(int position)
    {
        if (!HasNames(position))
        {
            return "";
        }

        var names = selection.Names[selection.Fields[position]];
        return $"""
            left join unnest({sql.Add(names.Keys.ToArray())}, {sql.Add(names.Values.ToArray())}) as name{position} (code, label)
                on name{position}.code = value{position}
            """;
    }

    private string Searching()
    {
        if (selection.Search.Trim() is not { Length: > 0 } search)
        {
            return "";
        }

        var pattern = sql.Add(TextSql.Patterns([search]));
        return $"where {string.Join(" or ", Positions.Select(position => $"{(HasNames(position) ? $"coalesce(name{position}.label, value{position})" : $"value{position}")} ilike any({pattern})"))}";
    }

    private bool HasNames(int position) => selection.Names.ContainsKey(selection.Fields[position]);
}
