using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Conversions;

public static class ConversionFields
{
    public const int MostValues = 10;

    public static IReadOnlyList<FilterField> All { get; } = [FilterField.Device, FilterField.Browser, FilterField.OperatingSystem, FilterField.Country];

    internal static string Expression(FilterField field) => All.Contains(field)
        ? $"coalesce({FieldSql.Expression(field)}, '')"
        : throw new ArgumentOutOfRangeException(nameof(field), field, "A conversion is not broken down by this field.");
}
