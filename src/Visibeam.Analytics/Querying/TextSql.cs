using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Querying;

internal static class TextSql
{
    private const char AnyText = '*';

    public static string Condition(string expression, FilterOperator filterOperator, IReadOnlyList<string> values, ReportSql sql)
    {
        var safe = $"coalesce({expression}, '')";
        return filterOperator switch
        {
            FilterOperator.Is => $"{expression} = any({sql.Add(values.ToArray())})",
            FilterOperator.IsNot => $"{safe} <> all({sql.Add(values.ToArray())})",
            FilterOperator.Contains => $"{expression} ilike any({sql.Add(Patterns(values))})",
            FilterOperator.DoesNotContain => $"{safe} not ilike all({sql.Add(Patterns(values))})",
            FilterOperator.Matches => $"{expression} ~* any({sql.Add(values.ToArray())})",
            FilterOperator.DoesNotMatch => $"{safe} !~* all({sql.Add(values.ToArray())})",
            _ => throw new ArgumentOutOfRangeException(nameof(filterOperator), filterOperator, "The operator has no condition."),
        };
    }

    public static bool IsNegative(FilterOperator filterOperator) =>
        filterOperator is FilterOperator.IsNot or FilterOperator.DoesNotContain or FilterOperator.DoesNotMatch;

    public static FilterOperator Positive(FilterOperator filterOperator) => filterOperator switch
    {
        FilterOperator.IsNot => FilterOperator.Is,
        FilterOperator.DoesNotContain => FilterOperator.Contains,
        FilterOperator.DoesNotMatch => FilterOperator.Matches,
        _ => filterOperator,
    };

    public static string[] Patterns(IReadOnlyList<string> values) => [.. values.Select(static value => $"%{Escape(value)}%")];

    public static string Wildcard(string expression, string value, ReportSql sql) => value.Contains(AnyText, StringComparison.Ordinal)
        ? $"{expression} like {sql.Add(Escape(value).Replace(AnyText, '%'))}"
        : $"{expression} = {sql.Add(value)}";

    private static string Escape(string value) => value
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal);
}
