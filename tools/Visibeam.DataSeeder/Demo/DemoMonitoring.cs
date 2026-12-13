using System.Text.Json;
using Visibeam.DataSeeder.Sampling;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.DataSeeder.Demo;

internal sealed class DemoMonitoring(Random random)
{
    private const double MeasuredShare = 0.5;
    private const double ErrorShare = 0.012;
    private const double PhoneFactor = 1.45;
    private const double Spread = 0.45;
    private const int SlowPages = 5;
    private const int DaysPerRelease = 18;
    private const int FirstRelease = 40;
    private const double LargestShift = 1;
    private const double LongestMilliseconds = 30_000;

    public IEnumerable<EventPayload> Of(EventPayload view, DemoVisit visit, DateTimeOffset until)
    {
        if (view.Kind != PayloadKinds.View)
        {
            yield break;
        }

        if (random.Chance(MeasuredShare))
        {
            yield return view with { Id = random.NextGuid(), Kind = PayloadKinds.Vitals, Referrer = null, Vitals = Vitals(view, visit.Visitor) };
        }

        var moment = view.At!.Value + random.Next(1, 4);
        if (random.Chance(ErrorShare) && moment < until.ToUnixTimeSeconds() && DemoErrors.All.Pick(random) is var error && error.HappensOn(visit.DaysBeforeEnd))
        {
            yield return view with { Id = random.NextGuid(), Kind = PayloadKinds.Error, Referrer = null, At = moment, Error = Error(error, visit.DaysBeforeEnd) };
        }
    }

    private VitalsPayload Vitals(EventPayload view, DemoVisitor visitor)
    {
        var isPhone = visitor.Client.UserAgent.Contains("Mobile", StringComparison.Ordinal);
        var weight = view.Title!.Sum(static letter => letter) % SlowPages;
        var factor = (isPhone ? PhoneFactor : 1) * (0.85 + (weight * 0.16));
        var firstByte = Around(240 * factor);
        var firstPaint = firstByte + Around(620 * factor);
        return new(
            Lcp: Math.Min(LongestMilliseconds, firstPaint + Around(760 * factor)),
            Inp: random.Chance(0.6) ? Math.Min(LongestMilliseconds, Around(85 * factor * factor)) : null,
            Cls: random.Chance(0.55) ? 0 : Math.Min(LargestShift, Around(0.05 * factor)),
            Fcp: Math.Min(LongestMilliseconds, firstPaint),
            Ttfb: Math.Min(LongestMilliseconds, firstByte),
            Age: null);
    }

    private double Around(double middle) =>
        middle * Math.Exp(Spread * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()));

    private ErrorPayload Error(DemoError error, int daysBeforeEnd) => new()
    {
        Name = error.Name,
        Message = error.Message,
        Stack = error.Stack,
        Handled = error.IsHandled,
        Release = $"2.{FirstRelease - (daysBeforeEnd / DaysPerRelease)}.0",
        Environment = random.Chance(0.94) ? "production" : "staging",
        Tags = JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["area"] = error.Area, ["signed_in"] = random.Chance(0.4) ? "yes" : "no" }),
    };
}
