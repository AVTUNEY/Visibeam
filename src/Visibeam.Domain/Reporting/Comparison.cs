namespace Visibeam.Domain.Reporting;

public static class Comparison
{
    public static DateRange? For(ComparisonKind kind, DateRange range, DateTimeOffset now)
    {
        if (kind == ComparisonKind.None || range.IsEmpty)
        {
            return null;
        }

        var compared = now < range.Until ? WholeHours(now - range.From) : range.Length;
        if (compared <= TimeSpan.Zero)
        {
            return null;
        }

        var previous = range.From - range.Length;
        return kind == ComparisonKind.YearBefore
            ? new(range.From.AddYears(-1), YearBeforeEnd(range.From + compared))
            : new(previous, previous + compared);
    }

    private static DateTimeOffset YearBeforeEnd(DateTimeOffset end) => end.AddTicks(-1).AddYears(-1).AddTicks(1);

    private static TimeSpan WholeHours(TimeSpan elapsed) => TimeSpan.FromHours(Math.Floor(elapsed.TotalHours));
}
