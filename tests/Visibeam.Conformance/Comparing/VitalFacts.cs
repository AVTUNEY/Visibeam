using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Comparing;

internal static class VitalFacts
{
    private const int ComparedDigits = 6;

    public static IReadOnlyList<WebVital> Vitals { get; } = Enum.GetValues<WebVital>();

    public static IReadOnlyList<FilterField> Fields { get; } = [FilterField.Path, FilterField.Title, FilterField.Device, FilterField.Browser];

    public static string Code(WebVital vital) => vital.ToString().ToLowerInvariant();

    public static string Code(FilterField field) => field.ToString().ToLowerInvariant();

    public static void AddSpread(this EventFacts facts, string name, double? median, double? typical, double? slowest)
    {
        facts.Add($"{name}.p50", Rounded(median));
        facts.Add($"{name}.p75", Rounded(typical));
        facts.Add($"{name}.p95", Rounded(slowest));
    }

    private static decimal Rounded(double? value) => Math.Round((decimal)(value ?? 0), ComparedDigits);
}
