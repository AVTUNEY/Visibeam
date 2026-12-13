using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Values;

public static class ValueQuery
{
    public static async Task<IReadOnlyList<string>> RunAsync(
        TenantSession session, ReportScope scope, FilterField field, string typed, IReadOnlyList<string>? codes, int limit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var expression = field switch
        {
            FilterField.EntryPage or FilterField.ExitPage => "events.path",
            FilterField.Event => "events.name",
            FilterField.Channel => "events.channel::text",
            _ => FieldSql.Expression(field),
        };
        var matches = codes is null
            ? $"{expression} ilike any({sql.Add(TextSql.Patterns([typed.Trim()]))})"
            : $"{expression} = any({sql.Add(codes.ToArray())})";
        await using var command = sql.Command(
            session,
            $"""
            select {expression} as value
            from events
            where {sql.Matching} and {expression} <> '' and {matches}
            group by 1
            order by count(*) desc, 1
            limit {sql.Add(limit)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var values = new List<string>();
        while (await reader.ReadAsync(cancellationToken))
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }
}
