namespace Visibeam.Domain.Reporting;

public static class FilterCode
{
    public const int MostValues = 50;

    private const char PartSeparator = ':';
    private const char ValueSeparator = ',';
    private const int Parts = 3;

    private static readonly Dictionary<FilterOperator, string> _operators = new()
    {
        [FilterOperator.Is] = "is",
        [FilterOperator.IsNot] = "not",
        [FilterOperator.Contains] = "has",
        [FilterOperator.DoesNotContain] = "lacks",
        [FilterOperator.Matches] = "like",
        [FilterOperator.DoesNotMatch] = "unlike",
    };

    public static string Format(ReportFilter filter) =>
        $"{filter.Field.ToString().ToLowerInvariant()}{PartSeparator}{_operators[filter.Operator]}{PartSeparator}"
        + string.Join(ValueSeparator, filter.Values.Select(Uri.EscapeDataString));

    public static ReportFilter? Parse(string? code)
    {
        var parts = code?.Split(PartSeparator, Parts);
        if (parts is not [var field, var name, var values]
            || !Enum.TryParse<FilterField>(field, ignoreCase: true, out var known)
            || !Enum.IsDefined(known)
            || char.IsDigit(field[0]))
        {
            return null;
        }

        var matching = _operators.Where(item => item.Value == name).Select(static item => (FilterOperator?)item.Key).FirstOrDefault();
        string[] decoded = [.. values.Split(ValueSeparator, StringSplitOptions.RemoveEmptyEntries).Take(MostValues).Select(Uri.UnescapeDataString)];
        return matching is { } filterOperator && decoded.Length > 0 ? new(known, filterOperator, decoded) : null;
    }
}
