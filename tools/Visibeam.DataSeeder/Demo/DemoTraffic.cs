using System.Text.Json;
using Visibeam.DataSeeder.Sampling;
using Visibeam.Ingestion.Enrichment;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.DataSeeder.Demo;

internal sealed class DemoTraffic(DemoTarget target, EventFactory factory, int seed, DateTimeOffset until, int totalDays)
{
    private const double Noise = 0.12;
    private const double MeanPauseSeconds = 48;
    private const double LongestPauseSeconds = 1_500;

    private const int MonitoringSeed = 7_919;

    private readonly DemoAudiencePool _audience = new(target.Site);
    private readonly DemoMonitoring _monitoring = new(Seeds.Create(seed, target.Site.Domain.Length, (int)target.Site.FirstVisitsPerDay, MonitoringSeed));

    public DateOnly LastDay { get; } = DateOnly.FromDateTime(until.UtcDateTime.AddTicks(-1));

    public List<CollectedEvent> EventsOf(DateOnly day)
    {
        var events = new List<CollectedEvent>();
        var daysBeforeEnd = LastDay.DayNumber - day.DayNumber;
        var random = Seeds.Create(seed, target.Site.Domain.Length, (int)target.Site.FirstVisitsPerDay, totalDays - daysBeforeEnd);
        var visits = (int)Math.Round(target.Site.VisitsOn(day, daysBeforeEnd, totalDays) * random.Between(1 - Noise, 1 + Noise));
        for (var number = 0; number < visits; number++)
        {
            var visit = new DemoVisit(random, _audience.Next(random), day, daysBeforeEnd);
            AddVisit(events, visit, Moment(random, day));
        }

        events.Sort(static (left, right) => left.OccurredAt.CompareTo(right.OccurredAt));
        return events;
    }

    private void AddVisit(List<CollectedEvent> events, DemoVisit visit, DateTimeOffset at)
    {
        var random = visit.Random;
        var source = target.Site.SourceFor(random, visit.DaysBeforeEnd);
        var previous = source.Referrer;
        var query = source.Query;
        foreach (var step in target.Site.Journey(visit))
        {
            var pause = step.Action is null && !step.IsIdentification ? 2 + random.Exponential(MeanPauseSeconds) : 1;
            if (at >= until)
            {
                return;
            }

            var url = $"https://{target.Site.Domain}{step.Page.Path}";
            var payload = Payload(visit, step, url + query, previous, at);
            events.Add(Collect(visit.Visitor, payload));
            events.AddRange(_monitoring.Of(payload, visit, until).Select(report => Collect(visit.Visitor, report)));
            previous = url;
            query = "";
            at = at.AddSeconds(Math.Min(LongestPauseSeconds, pause));
        }
    }

    private EventPayload Payload(DemoVisit visit, DemoStep step, string url, string? referrer, DateTimeOffset at) => new()
    {
        Site = target.SiteId,
        Id = visit.Random.NextGuid(),
        Kind = step.IsIdentification ? PayloadKinds.Identify : step.Action is null ? PayloadKinds.View : PayloadKinds.Event,
        Url = url,
        Referrer = referrer,
        Title = step.Page.Title,
        Screen = visit.Visitor.Screen,
        Language = visit.Visitor.Place.Language,
        Name = step.Action,
        Visitor = step.Identity,
        Properties = step.Properties is null ? null : JsonSerializer.SerializeToElement(step.Properties),
        At = at.ToUnixTimeSeconds(),
    };

    private CollectedEvent Collect(DemoVisitor visitor, EventPayload payload)
    {
        var place = visitor.Place;
        var origin = new RequestOrigin(visitor.Address, visitor.Client.UserAgent, new(place.Country, place.Region, place.City));
        var outcome = factory.Create(payload, new(target.SiteId, target.WorkspaceId), origin);
        return outcome.Event ?? throw new InvalidOperationException($"The demo event was not accepted: {outcome.Problem?.Message}");
    }

    private DateTimeOffset Moment(Random random, DateOnly day) =>
        new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
            .AddHours(target.Site.Hours.Pick(random))
            .AddSeconds(random.Next((int)TimeSpan.FromHours(1).TotalSeconds));
}
