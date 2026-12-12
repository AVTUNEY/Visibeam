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

        var from = kind == ComparisonKind.YearBefore ? range.From.AddYears(-1) : range.From - range.Length;
        var until = kind == ComparisonKind.YearBefore ? (range.From + compared).AddYears(-1) : from + compared;
        return new(from, until);
    }

    private static TimeSpan WholeHours(TimeSpan elapsed) => TimeSpan.FromHours(Math.Floor(elapsed.TotalHours));
}
