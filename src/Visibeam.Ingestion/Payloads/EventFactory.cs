using System.Net;
using Visibeam.Domain.Events;
using Visibeam.Domain.Text;
using Visibeam.Ingestion.Enrichment;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Identity;
using Visibeam.Ingestion.Monitoring;
using Visibeam.Ingestion.Sites;

namespace Visibeam.Ingestion.Payloads;

public sealed class EventFactory(
    CollectionOptions options,
    SessionKeyFactory sessionKeys,
    IPlaceFinder places,
    NetworkList blockedNetworks,
    TimeProvider clock)
{
    private static readonly DateTimeOffset _earliest = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan _clockTolerance = TimeSpan.FromHours(24);

    private readonly PageReader _pages = new(options.RemoveTrailingSlash);

    public EventOutcome Create(EventPayload payload, CollectedSite site, RequestOrigin origin)
    {
        if (payload.HasServerSideFields && !options.AcceptServerSideFields)
        {
            return EventOutcome.Rejected(PayloadProblem.ServerSideFieldsDisabled);
        }

        var userAgent = payload.UserAgent ?? origin.UserAgent ?? "";
        var address = IPAddress.TryParse(payload.Ip, out var explicitAddress) ? explicitAddress : origin.Address;
        if ((options.FilterBots && BotDetector.IsBot(userAgent)) || blockedNetworks.Contains(address))
        {
            return EventOutcome.Ignored;
        }

        if (ReadKind(payload) is not { } kind)
        {
            return EventOutcome.Rejected(PayloadProblem.UnknownKind);
        }

        var occurredAt = payload.At is { } seconds ? FromUnixSeconds(seconds) : clock.GetUtcNow();
        if (occurredAt is null || occurredAt < _earliest || occurredAt > clock.GetUtcNow() + _clockTolerance)
        {
            return EventOutcome.Rejected(PayloadProblem.InvalidTime);
        }

        var parts = new EventParts(kind, occurredAt.Value, address, userAgent);
        return kind is EventKind.Vitals or EventKind.Error ? CreateMonitored(payload, site, origin, parts) : CreateActivity(payload, site, origin, parts);
    }

    private EventOutcome CreateActivity(EventPayload payload, CollectedSite site, RequestOrigin origin, EventParts parts)
    {
        var kind = parts.Kind;
        var properties = new List<EventProperty>();
        var problem = _pages.Read(payload, out var page) ?? Validate(payload, kind) ?? ReadProperties(payload, properties);
        if (problem is not null)
        {
            return EventOutcome.Rejected(problem);
        }

        return EventOutcome.Accepted(Build(payload, site, origin, parts, page) with
        {
            Name = kind == EventKind.Custom ? SafeText.Clean(payload.Name, FieldLengths.EventName) : null,
            Properties = properties,
            Revenue = kind == EventKind.Custom ? RevenueReader.Read(properties) : null,
        });
    }

    private EventOutcome CreateMonitored(EventPayload payload, CollectedSite site, RequestOrigin origin, EventParts parts)
    {
        if (_pages.Read(payload, out var page) is { } problem)
        {
            return EventOutcome.Rejected(problem);
        }

        if (parts.Kind == EventKind.Vitals)
        {
            var seen = parts with { OccurredAt = parts.OccurredAt - VitalsReader.Age(payload.Vitals) };
            return VitalsReader.Read(payload.Vitals) is { } vitals
                ? EventOutcome.Accepted(Build(payload, site, origin, seen, page) with { Vitals = vitals })
                : EventOutcome.Rejected(PayloadProblem.NoVitals);
        }

        return ErrorReader.Read(payload.Error, site.Id) is { } error
            ? EventOutcome.Accepted(Build(payload, site, origin, parts, ErrorReader.WithoutSecrets(page)) with { Error = error })
            : EventOutcome.Rejected(PayloadProblem.ErrorRequired);
    }

    private CollectedEvent Build(EventPayload payload, CollectedSite site, RequestOrigin origin, EventParts parts, PageDetails page)
    {
        var place = payload.Ip is null && origin.EdgePlace is { } edge ? edge : places.Find(parts.Address);
        return new()
        {
            Id = payload.Id is { } id && id != Guid.Empty ? id : Guid.CreateVersion7(clock.GetUtcNow()),
            WorkspaceId = site.WorkspaceId,
            SiteId = site.Id,
            Kind = parts.Kind,
            OccurredAt = parts.OccurredAt,
            SessionKey = sessionKeys.Create(site.Id, parts.Address, parts.UserAgent, payload.Salt, parts.OccurredAt),
            DistinctId = SafeText.Clean(payload.Visitor, FieldLengths.DistinctId),
            Visitor = VisitorReader.Read(payload, parts.UserAgent, place),
            Page = page,
            Tag = SafeText.Clean(payload.Tag, FieldLengths.Tag),
        };
    }

    private static EventKind? ReadKind(EventPayload payload) => payload.Kind switch
    {
        null or PayloadKinds.View => EventKind.View,
        PayloadKinds.Event => EventKind.Custom,
        PayloadKinds.Identify => EventKind.Identify,
        PayloadKinds.Vitals => EventKind.Vitals,
        PayloadKinds.Error => EventKind.Error,
        _ => null,
    };

    private static PayloadProblem? Validate(EventPayload payload, EventKind kind) =>
        kind == EventKind.Custom && SafeText.Clean(payload.Name, FieldLengths.EventName) is null ? PayloadProblem.NameRequired : null;

    private static PayloadProblem? ReadProperties(EventPayload payload, List<EventProperty> properties) =>
        payload.Properties is { ValueKind: not System.Text.Json.JsonValueKind.Null } source ? PropertyReader.Read(source, properties) : null;

    private static DateTimeOffset? FromUnixSeconds(long seconds) =>
        seconds is >= 0 and <= int.MaxValue ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;
}
