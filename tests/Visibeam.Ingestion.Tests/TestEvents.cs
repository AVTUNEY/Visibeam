using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Ingestion.Enrichment;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Identity;
using Visibeam.Ingestion.Payloads;
using Visibeam.Ingestion.Sites;

namespace Visibeam.Ingestion.Tests;

internal static class TestEvents
{
    public const string Chrome =
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";

    public static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    public static readonly CollectedSite Site = new(Guid.Parse("10000000-0000-0000-0000-000000000001"), Guid.Parse("20000000-0000-0000-0000-000000000001"));

    public static readonly RequestOrigin Origin = new(IPAddress.Parse("203.0.113.7"), Chrome);

    private static readonly byte[] _secret = new byte[32];

    public static EventOutcome Create(EventPayload payload, CollectionOptions? options = null, RequestOrigin? origin = null)
    {
        var settings = options ?? new CollectionOptions { AcceptServerSideFields = true };
        var factory = new EventFactory(
            settings,
            new SessionKeyFactory(_secret, settings.SaltRotation, settings.AllowClientSalt),
            new GeoDatabase(null),
            new NetworkList(settings.BlockedNetworks),
            new FakeTimeProvider(Now));
        return factory.Create(payload with { Site = Site.Id }, Site, origin ?? Origin);
    }

    public static CollectedEvent Accepted(EventPayload payload, CollectionOptions? options = null)
    {
        var outcome = Create(payload, options);
        Assert.Null(outcome.Problem);
        return Assert.IsType<CollectedEvent>(outcome.Event);
    }

    public static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement;
}
