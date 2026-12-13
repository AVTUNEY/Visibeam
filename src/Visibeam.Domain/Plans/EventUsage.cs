namespace Visibeam.Domain.Plans;

public sealed record EventUsage(DateOnly Today, DateOnly? Since, IReadOnlyDictionary<DateOnly, long> Days)
{
    public const int LongestAverage = 7;

    private const double NearShare = 0.8;

    public long Total => Days.Where(entry => entry.Key >= FirstDay).Sum(static entry => entry.Value);

    public int DaysInMonth => DateTime.DaysInMonth(Today.Year, Today.Month);

    public DateOnly FirstDay => new(Today.Year, Today.Month, 1);

    public DateOnly NextMonth => FirstDay.AddMonths(1);

    public long On(DateOnly day) => Days.GetValueOrDefault(day);

    public UsageLevel LevelFor(Plan plan) =>
        plan.MonthlyEvents is not { } quota ? UsageLevel.Fine
        : Total >= quota + plan.GraceEvents ? UsageLevel.Refused
        : Total >= quota ? UsageLevel.Reached
        : Total >= quota * NearShare ? UsageLevel.Near
        : UsageLevel.Fine;

    public long? Forecast()
    {
        if (Since is not { } first || first >= Today)
        {
            return null;
        }

        var finished = Math.Min(LongestAverage, Today.DayNumber - first.DayNumber);
        var average = Enumerable.Range(1, finished).Sum(back => On(Today.AddDays(-back))) / (double)finished;
        var today = Math.Max(average, On(Today));
        return (long)Math.Round(Total - On(Today) + today + (average * (DaysInMonth - Today.Day)));
    }
}
