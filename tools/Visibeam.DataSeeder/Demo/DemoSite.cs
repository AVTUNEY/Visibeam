using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Demo;

internal sealed record DemoSite
{
    private const int WeeksOfHoliday = 2;

    public required string Key { get; init; }

    public required string Name { get; init; }

    public required string Domain { get; init; }

    public required double FirstVisitsPerDay { get; init; }

    public required double LastVisitsPerDay { get; init; }

    public required double WeekendFactor { get; init; }

    public required double ReturningShare { get; init; }

    public required Weighted<int> Hours { get; init; }

    public required Weighted<DemoSource> Sources { get; init; }

    public required Weighted<DemoClient> Clients { get; init; }

    public required Weighted<DemoPlace> Places { get; init; }

    public required IReadOnlyList<DemoMoment> Moments { get; init; }

    public required Func<DemoVisit, IEnumerable<DemoStep>> Journey { get; init; }

    public double VisitsOn(DateOnly day, int daysBeforeEnd, int totalDays)
    {
        var progress = 1 - ((double)daysBeforeEnd / totalDays);
        var level = FirstVisitsPerDay + ((LastVisitsPerDay - FirstVisitsPerDay) * progress);
        var weekday = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? WeekendFactor : 1;
        var season = day is { Month: 1, Day: <= WeeksOfHoliday * 7 } ? 0.8 : 1;
        return level * weekday * season * Moments.Where(moment => moment.Covers(daysBeforeEnd)).Aggregate(1.0, static (factor, moment) => factor * moment.Factor);
    }

    public DemoSource SourceFor(Random random, int daysBeforeEnd)
    {
        var moment = Moments.FirstOrDefault(moment => moment.Source is not null && moment.Covers(daysBeforeEnd));
        return moment is not null && random.Chance(1 - (1 / moment.Factor)) ? moment.Source! : Sources.Pick(random);
    }
}
