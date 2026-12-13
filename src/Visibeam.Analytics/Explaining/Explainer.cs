using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Explaining;

public static class Explainer
{
    public const int SpreadsAllowed = 3;
    public const double SmallestPart = 0.02;

    private const int MostCauses = 6;
    private const int MostOfOneField = 2;

    public static Explanation Explain(HeadlineMetric metric, Movement total, IReadOnlyDictionary<FilterField, IReadOnlyList<Movement>> values)
    {
        var (now, before) = (total.Now.Of(metric), total.Before.Of(metric));
        var explanation = new Explanation(metric, now, before, Variation(metric, total), []);
        if (before == 0)
        {
            return explanation;
        }

        var causes = values
            .SelectMany(field => field.Value
                .Where(value => StandsOut(metric, value, total))
                .Select(value => ToCause(field.Key, value, explanation))
                .OrderByDescending(static cause => Math.Abs(cause.Difference)).ThenBy(static cause => cause.Value, StringComparer.Ordinal)
                .Take(MostOfOneField))
            .OrderByDescending(static cause => Math.Abs(cause.Difference))
            .ThenBy(static cause => cause.Field).ThenBy(static cause => cause.Value, StringComparer.Ordinal)
            .Take(MostCauses);
        return explanation with { Causes = [.. causes] };
    }

    private static bool StandsOut(HeadlineMetric metric, Movement value, Movement total)
    {
        var (now, before) = (value.Now.Of(metric), value.Before.Of(metric));
        var difference = now - before;
        var smallest = SmallestPart * Math.Max(total.Now.Of(metric), total.Before.Of(metric));
        if (Math.Abs(difference) < Math.Max(smallest, Variation(metric, value)))
        {
            return false;
        }

        var (restNow, restBefore) = (total.Now.Of(metric) - now, total.Before.Of(metric) - before);
        if (restNow <= 0 && restBefore <= 0)
        {
            return false;
        }

        var pace = restBefore <= 0 ? 1 : (double)restNow / restBefore;
        var beyond = now - (before * pace);
        return Math.Sign(beyond) == Math.Sign(difference) && Math.Abs(beyond) >= SpreadsAllowed * Math.Sqrt(VarianceBeyond(metric, value, total, pace, restBefore));
    }

    private static double VarianceBeyond(HeadlineMetric metric, Movement value, Movement total, double pace, long restBefore)
    {
        var own = value.Now.Variance(metric) + (pace * pace * value.Before.Variance(metric));
        if (restBefore <= 0)
        {
            return own;
        }

        var restNow = Math.Max(0, total.Now.Variance(metric) - value.Now.Variance(metric));
        var restEarlier = Math.Max(0, total.Before.Variance(metric) - value.Before.Variance(metric));
        var weight = (double)value.Before.Of(metric) / restBefore;
        return own + (weight * weight * (restNow + (pace * pace * restEarlier)));
    }

    private static double Variation(HeadlineMetric metric, Movement movement) =>
        SpreadsAllowed * Math.Sqrt(movement.Now.Variance(metric) + movement.Before.Variance(metric));

    private static Cause ToCause(FilterField field, Movement value, Explanation whole)
    {
        var (now, before) = (value.Now.Of(whole.Metric), value.Before.Of(whole.Metric));
        return new(field, value.Value, now, before, whole.HasMoved ? (double)(now - before) / whole.Difference : null);
    }
}
