using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Alerts;

public static class AlertReadings
{
    public static async Task<IReadOnlyList<AlertReading>> RunAsync(
        TenantSession session,
        Guid siteId,
        AlertCondition condition,
        IReadOnlyList<DateRange> windows,
        TimeZoneInfo zone,
        DateTimeOffset? firstEventAt,
        CancellationToken cancellationToken)
    {
        DateRange[] judged = [.. windows.Where(HasHistory)];
        if (judged.Length == 0)
        {
            return [];
        }

        var earlier = condition.Test == AlertTest.Unusual
            ? judged.ToDictionary(static window => window, window => AlertWindows.SameInEarlierWeeks(window, condition.Unit, zone).Where(HasHistory).ToArray())
            : [];
        DateRange[] all = [.. judged.Concat(earlier.Values.SelectMany(static same => same)).Distinct().OrderBy(static window => window.From)];
        var numbers = await WindowQuery.RunAsync(session, siteId, all, condition.EventName, cancellationToken);
        var byWindow = all.Zip(numbers).ToDictionary(static pair => pair.First, static pair => pair.Second);
        return [.. judged.Select(window => Read(condition, window, byWindow, earlier.GetValueOrDefault(window, [])))];

        bool HasHistory(DateRange window) => firstEventAt is { } first && window.From >= first;
    }

    private static AlertReading Read(
        AlertCondition condition, DateRange window, Dictionary<DateRange, WindowNumbers> numbers, IReadOnlyList<DateRange> earlier)
    {
        var current = numbers[window];
        double[] before = [.. earlier.Select(same => numbers[same].Of(condition.Metric)).OfType<double>()];
        var normal = condition switch
        {
            { Test: not AlertTest.Unusual } => null,
            { Metric: AlertMetric.BounceRate } => NormalRange.OfRates(before, current.Visits),
            _ => NormalRange.OfCounts(before),
        };
        var value = current.Of(condition.Metric);
        return new(window, value, normal, value is { } known && condition.Fires(known, normal));
    }
}
