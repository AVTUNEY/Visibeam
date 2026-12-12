namespace Visibeam.Conformance.Scenarios;

internal sealed class TrafficGenerator(CaseTraffic traffic, TrafficPools pools, IReadOnlyDictionary<string, string> agents)
{
    private const int HoursPerDay = 24;
    private const int LatestStart = 600;
    private const int LongestPause = 590;
    private const int MostEventsPerVisit = 5;
    private const int CustomEventOneIn = 5;

    private readonly Random _random = new(traffic.Seed);

    public IReadOnlyList<TrafficEvent> Generate(DateTimeOffset from, string host)
    {
        var visitors = Enumerable.Range(0, traffic.Visitors).Select(index => Visitor(index, from, host)).ToArray();
        var taken = new HashSet<(int Visitor, int Hour)>();
        var events = new List<TrafficEvent>();
        while (taken.Count < traffic.Visits)
        {
            var visitor = _random.Next(visitors.Length);
            var hour = _random.Next(traffic.Days * HoursPerDay / 2) * 2;
            if (taken.Add((visitor, hour)))
            {
                AddVisit(events, visitors[visitor], from.AddHours(hour).AddSeconds(_random.Next(LatestStart)));
            }
        }

        return [.. events.OrderBy(static item => item.At).Select(static (item, position) => item with { Position = position })];
    }

    private void AddVisit(List<TrafficEvent> events, TrafficEvent visitor, DateTimeOffset startsAt)
    {
        var at = startsAt;
        var count = 1 + _random.Next(MostEventsPerVisit);
        for (var index = 0; index < count; index++)
        {
            var isCustom = index > 0 && _random.Next(CustomEventOneIn) == 0;
            events.Add(visitor with
            {
                At = at,
                Url = Pick(pools.Urls),
                Title = isCustom ? null : $"Page {_random.Next(MostEventsPerVisit)}",
                Referrer = index == 0 ? Pick(pools.Referrers) : $"https://{visitor.Host}/",
                Name = isCustom ? Pick(pools.EventNames) : null,
            });
            at = at.AddSeconds(1 + _random.Next(LongestPause));
        }
    }

    private TrafficEvent Visitor(int index, DateTimeOffset from, string host) => new()
    {
        Position = 0,
        At = from,
        VisitorKey = $"generated-{index}",
        Ip = pools.Ips[index % pools.Ips.Count],
        UserAgent = agents[pools.Agents[index % pools.Agents.Count]],
        Host = host,
        Url = "/",
        Screen = Pick(pools.Screens),
        Language = Pick(pools.Languages),
    };

    private string Pick(List<string> values) => values[_random.Next(values.Count)];
}
