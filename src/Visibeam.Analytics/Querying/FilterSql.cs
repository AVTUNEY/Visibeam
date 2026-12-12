using System.Text;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Querying;

internal static class FilterSql
{
    public static string Build(IReadOnlyList<ReportFilter> filters, ReportSql sql)
    {
        var conditions = new StringBuilder();
        foreach (var filter in filters.Where(static filter => filter.Values.Count > 0))
        {
            conditions.Append(" and ").Append(Condition(filter, sql));
        }

        return conditions.ToString();
    }

    private static string Condition(ReportFilter filter, ReportSql sql)
    {
        var field = FieldSql.Expression(filter.Field);
        return filter.Operator switch
        {
            FilterOperator.Is => $"{field} = any({sql.Add(filter.Values.ToArray())})",
            FilterOperator.IsNot => $"coalesce({field}, '') <> all({sql.Add(filter.Values.ToArray())})",
            FilterOperator.Contains => $"{field} ilike any({sql.Add(Patterns(filter.Values))})",
            FilterOperator.DoesNotContain => $"coalesce({field}, '') not ilike all({sql.Add(Patterns(filter.Values))})",
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter.Operator, "The operator has no condition."),
        };
    }

    private static string[] Patterns(IReadOnlyList<string> values) => [.. values.Select(static value => $"%{Escape(value)}%")];

    private static string Escape(string value) => value
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal);
}
