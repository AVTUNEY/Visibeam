using Visibeam.Analytics.Attribution;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Properties;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Scenarios;

public sealed class ScenarioBuilder
{
    private const string Headline = "headline";
    private const string Series = "series";
    private const string Activity = "activity";
    private const string Lists = "lists";
    private const string Trend = "trend";
    private const string Sessions = "sessions";
    private const string Weekly = "weekly";
    private const string Realtime = "realtime";
    private const string EventReports = "events";
    private const string Behaviour = "behaviour";
    private const string Retention = "retention";
    private const string Vitals = "vitals";
    private const string Recording = "recording";
    private const string Campaigns = "campaigns";
    private const string Revenue = "revenue";
    private const string Attribution = "attribution";
    private const string FullPrefix = "full.";

    private static readonly string[] _sections = [Headline, Series, Activity, Lists, Trend, Sessions, Weekly, Realtime, EventReports, Behaviour, Retention, Campaigns, Revenue, Attribution, Vitals, Recording];
    private static readonly ListKind[] _allLists = [.. Enum.GetValues<ListKind>().Where(static kind => kind != ListKind.ReferrerBrands)];
    private static readonly string[] _fullLists = [.. Enum.GetValues<ListKind>().Select(FullName)];

    private readonly Dictionary<string, string> _agents = YamlFile.Load<Dictionary<string, string>>("fixtures", "agents.yml");
    private readonly TrafficPools _pools = YamlFile.Load<TrafficPools>("fixtures", "traffic.yml");

    public Scenario Build(ConformanceCase source, DateTimeOffset now)
    {
        var clock = new CaseClock(now);
        return new(source.Kind, source.CarryToken, Events(source, clock), [.. source.Reports.Select(report => Report(report, clock, now))]);
    }

    private IReadOnlyList<TrafficEvent> Events(ConformanceCase source, CaseClock clock)
    {
        if (source.Traffic is { } traffic)
        {
            return new TrafficGenerator(traffic, _pools, _agents).Generate(clock.Read(traffic.From), source.Host);
        }

        var events = new List<TrafficEvent>();
        foreach (var item in source.Events)
        {
            var at = item.At is null ? events[^1].At + CaseClock.Duration(item.After ?? "0s") : clock.Read(item.At);
            events.Add(Event(source, item, at, events.Count));
        }

        return events;
    }

    private TrafficEvent Event(ConformanceCase source, CaseEvent item, DateTimeOffset at, int position)
    {
        var visitor = source.Visitors[item.Visitor];
        return new()
        {
            Position = position,
            At = at,
            VisitorKey = item.Visitor,
            Ip = item.Ip ?? visitor.Ip,
            UserAgent = visitor.Agent is null ? null : _agents[visitor.Agent],
            Host = item.Host ?? source.Host,
            Url = item.Url,
            Referrer = item.Referrer,
            Title = item.Title,
            Screen = item.Screen ?? visitor.Screen,
            Language = item.Language ?? visitor.Language,
            Name = item.Name,
            Tag = item.Tag,
            Identity = item.Identity,
            IsIdentify = item.Identify,
            Properties = item.Properties,
            Vitals = item.Vitals,
            Recorded = item.Recorded,
            StartsPage = item.NewPage,
            Sends = item.Sends,
        };
    }

    private static ReportRequest Report(CaseReport report, CaseClock clock, DateTimeOffset now)
    {
        var unknown = report.Show.Except([.. _sections, .. _allLists.Select(ListNames.Of), .. _fullLists], StringComparer.Ordinal).ToArray();
        if (unknown.Length > 0)
        {
            throw new FormatException($"Report '{report.Name}' asks for unknown sections: {string.Join(", ", unknown)}.");
        }

        return new(
            report.Name,
            Range(report, clock, now),
            report.Zone,
            report.Unit,
            report.Compare,
            Filters(report.Filters),
            Wants(report, Headline),
            Wants(report, Series),
            report.Show.Contains(Activity),
            Wants(report, Lists) ? _allLists : [.. _allLists.Where(kind => report.Show.Contains(ListNames.Of(kind)))],
            report.Show.Contains(EventReports) ? new(report.Event, [.. report.Properties.Select(Property)]) : null)
        {
            FullLists = [.. Enum.GetValues<ListKind>().Where(kind => report.Show.Contains(FullName(kind)))],
            Breakdown = report.Breakdown,
            WantsTrend = report.Show.Contains(Trend),
            AsSegment = report.Segment,
            Cohort = report.Cohort is { } cohort ? Cohort(cohort, report.Zone, now) : null,
            Find = report.Find,
            WantsSessions = report.Show.Contains(Sessions),
            WantsWeekly = report.Show.Contains(Weekly),
            WantsRealtime = report.Show.Contains(Realtime),
            Behaviour = report.Show.Contains(Behaviour) || report.Show.Contains(Retention)
                ? new(report.Goal?.ToStep(), report.Funnel?.ToDefinition(), report.By, report.Journey?.ToRequest(), report.Show.Contains(Retention))
                : null,
            Growth = Growth(report),
            WantsVitals = report.Show.Contains(Vitals),
            WantsRecording = report.Show.Contains(Recording),
        };
    }

    private static GrowthRequest? Growth(CaseReport report)
    {
        Conversion? conversion = report.Show.Contains(Attribution)
            ? report.Page is { } page ? new(ConversionKind.Page, page) : new(ConversionKind.Event, report.Event!)
            : null;
        var request = new GrowthRequest(report.Show.Contains(Campaigns), report.Show.Contains(Revenue) ? report.Currency : null, conversion);
        return request.IsEmpty ? null : request;
    }

    private static PropertyKey Property(string code)
    {
        var separator = code.IndexOf('.', StringComparison.Ordinal);
        return new(code[(separator + 1)..], Enum.Parse<PropertyKind>(code[..separator], ignoreCase: true));
    }

    private static string FullName(ListKind kind) => FullPrefix + ListNames.Of(kind);

    private static CohortFilter Cohort(CaseCohort cohort, string zone, DateTimeOffset now) => new(
        Days(cohort.Days, zone, now),
        cohort.Event is { } name ? new(CohortActionKind.Event, name) : new(CohortActionKind.Page, cohort.Page!),
        new() { Fields = Filters(cohort.Filters) });

    private static IReadOnlyList<ReportFilter> Filters(List<CaseFilter> filters) =>
        [.. filters.Select(static filter => new ReportFilter(filter.Field, filter.Operator, filter.Values))];

    private static DateRange Days(string days, string zone, DateTimeOffset now) =>
        RangeSelection.Parse(days)!.Resolve(now, TimeZoneInfo.FindSystemTimeZoneById(zone), DayOfWeek.Monday, null);

    private static DateRange Range(CaseReport report, CaseClock clock, DateTimeOffset now) => report.Days is { } days
        ? Days(days, report.Zone, now)
        : new(clock.Read(report.From!), clock.Read(report.Until!));

    private static bool Wants(CaseReport report, string section) => report.Show.Count == 0 || report.Show.Contains(section);
}
