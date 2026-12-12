using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Bulk;

internal sealed class BulkPlan
{
    private const double FirstDayWeight = 0.3;
    private const double LastDayWeight = 1.75;
    private const double WeekendWeight = 0.7;

    private static readonly (string Name, (string Name, double Share, int Pages)[] Sites)[] _layout =
    [
        ("Load Alpha", [("alpha-main", 0.66, 4000), ("alpha-docs", 0.09, 1200)]),
        ("Load Beta", [("beta-shop", 0.12, 2500), ("beta-blog", 0.04, 600)]),
        ("Load Gamma", [("gamma-app", 0.06, 300), ("gamma-site", 0.03, 150)]),
    ];

    private readonly double[] _dayWeights;

    private BulkPlan(BulkOptions options, DateOnly firstDay, IReadOnlyList<BulkWorkspace> workspaces)
    {
        Options = options;
        FirstDay = firstDay;
        Workspaces = workspaces;
        Sites = [.. workspaces.SelectMany(static workspace => workspace.Sites)];
        _dayWeights = [.. Enumerable.Range(0, LastDay.DayNumber - firstDay.DayNumber + 1).Select(WeightOf)];
    }

    public BulkOptions Options { get; }

    public DateOnly FirstDay { get; }

    public DateOnly LastDay => LastDayBefore(Options.Until);

    public IReadOnlyList<BulkWorkspace> Workspaces { get; }

    public IReadOnlyList<BulkSite> Sites { get; }

    public IReadOnlyList<DateOnly> Months =>
        [.. Enumerable.Range(0, Options.Months).Select(month => new DateOnly(FirstDay.Year, FirstDay.Month, 1).AddMonths(month))];

    public static BulkPlan Create(BulkOptions options)
    {
        var random = Seeds.Create(options.Seed);
        var workspaces = _layout.Select(entry =>
        {
            var id = random.NextGuid();
            var sites = entry.Sites.Select(site => new BulkSite(random.NextGuid(), id, site.Name, $"{site.Name}.example", site.Share, site.Pages));
            return new BulkWorkspace(id, entry.Name, entry.Name.ToLowerInvariant().Replace(' ', '-'), [.. sites]);
        });
        var last = LastDayBefore(options.Until);
        return new(options, new DateOnly(last.Year, last.Month, 1).AddMonths(1 - options.Months), [.. workspaces]);
    }

    public Weighted<DateOnly> DaysOf(DateOnly month) => new(Days(month).Select(day => (day, _dayWeights[day.DayNumber - FirstDay.DayNumber])));

    public int EventsOf(BulkSite site, DateOnly month) =>
        (int)(Cumulative(site, Days(month)[^1]) - Cumulative(site, month.AddDays(-1)));

    private static DateOnly LastDayBefore(DateTimeOffset until) => DateOnly.FromDateTime(until.UtcDateTime.AddTicks(-1));

    private DateOnly[] Days(DateOnly month) =>
        [.. Enumerable.Range(0, DateTime.DaysInMonth(month.Year, month.Month)).Select(month.AddDays).Where(day => day <= LastDay)];

    private long Cumulative(BulkSite site, DateOnly day)
    {
        var share = _dayWeights.Take(day.DayNumber - FirstDay.DayNumber + 1).Sum() / _dayWeights.Sum();
        var total = (long)(Options.Events * Sites.TakeWhile(other => other != site).Append(site).Sum(static item => item.Share));
        var before = (long)(Options.Events * Sites.TakeWhile(other => other != site).Sum(static item => item.Share));
        return (long)Math.Round((total - before) * share);
    }

    private double WeightOf(int offset)
    {
        var length = LastDay.DayNumber - FirstDay.DayNumber + 1;
        var growth = FirstDayWeight + ((LastDayWeight - FirstDayWeight) * offset / length);
        return FirstDay.AddDays(offset).DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? growth * WeekendWeight : growth;
    }
}
