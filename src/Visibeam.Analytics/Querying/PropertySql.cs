using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Querying;

internal static class PropertySql
{
    public static string Condition(PropertyFilter filter, string table, string zone, ReportSql sql) =>
        $"{table}.key = {sql.Add(filter.Key)} and {table}.kind = {(short)filter.Kind} and {Value(filter, table, zone, sql)}";

    private static string Value(PropertyFilter filter, string table, string zone, ReportSql sql) => filter.Kind switch
    {
        PropertyKind.Number => $"{table}.number_value {Comparison(filter.Operator)} {sql.Add(Number(filter.Value))}",
        PropertyKind.Date => $"({table}.date_value at time zone {zone})::date {Comparison(filter.Operator)} {sql.Add(Date(filter.Value))}",
        PropertyKind.List => List(filter, table, sql),
        _ => TextSql.Condition($"{table}.text_value", Text(filter.Operator), [filter.Value], sql),
    };

    private static string List(PropertyFilter filter, string table, ReportSql sql)
    {
        var contains = $"coalesce({table}.text_value, '[]')::jsonb ? {sql.Add(filter.Value)}";
        return filter.Operator == PropertyOperator.DoesNotContain ? $"not ({contains})" : contains;
    }

    private static string Comparison(PropertyOperator propertyOperator) => propertyOperator switch
    {
        PropertyOperator.Is => "=",
        PropertyOperator.IsNot => "<>",
        PropertyOperator.Above or PropertyOperator.After => ">",
        PropertyOperator.AtLeast => ">=",
        PropertyOperator.Below or PropertyOperator.Before => "<",
        PropertyOperator.AtMost => "<=",
        _ => throw new ArgumentOutOfRangeException(nameof(propertyOperator), propertyOperator, "The operator does not compare."),
    };

    private static FilterOperator Text(PropertyOperator propertyOperator) => propertyOperator switch
    {
        PropertyOperator.Is => FilterOperator.Is,
        PropertyOperator.IsNot => FilterOperator.IsNot,
        PropertyOperator.Contains => FilterOperator.Contains,
        PropertyOperator.DoesNotContain => FilterOperator.DoesNotContain,
        PropertyOperator.Matches => FilterOperator.Matches,
        PropertyOperator.DoesNotMatch => FilterOperator.DoesNotMatch,
        _ => throw new ArgumentOutOfRangeException(nameof(propertyOperator), propertyOperator, "The operator is not for text."),
    };

    private static decimal Number(string value) =>
        PropertyValues.TryNumber(value, out var number) ? number : throw new ArgumentException("The value is not a number.", nameof(value));

    private static DateOnly Date(string value) =>
        PropertyValues.TryDate(value, out var date) ? date : throw new ArgumentException("The value is not a date.", nameof(value));
}
