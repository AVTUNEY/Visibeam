using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Ingestion.Monitoring;

internal static class VitalsReader
{
    private const double LongestMilliseconds = 600_000;
    private const double LargestShift = 1_000;
    private const double OldestSeconds = 86_400;
    private const int MillisecondDigits = 1;
    private const int ShiftDigits = 4;

    public static WebVitals? Read(VitalsPayload? payload)
    {
        if (payload is null)
        {
            return null;
        }

        var vitals = new WebVitals(
            Within(payload.Lcp, LongestMilliseconds, MillisecondDigits),
            Within(payload.Inp, LongestMilliseconds, MillisecondDigits),
            Within(payload.Cls, LargestShift, ShiftDigits),
            Within(payload.Fcp, LongestMilliseconds, MillisecondDigits),
            Within(payload.Ttfb, LongestMilliseconds, MillisecondDigits));
        return vitals.IsEmpty ? null : vitals;
    }

    public static TimeSpan Age(VitalsPayload? payload) =>
        payload?.Age is > 0 and <= OldestSeconds ? TimeSpan.FromSeconds(payload.Age.Value) : TimeSpan.Zero;

    private static double? Within(double? value, double limit, int digits) =>
        value is >= 0 && value <= limit ? Math.Round(value.Value, digits, MidpointRounding.AwayFromZero) : null;
}
