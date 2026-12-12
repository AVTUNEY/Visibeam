using Visibeam.Domain.Events;
using Visibeam.Domain.Text;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Ingestion.Enrichment;

internal static class VisitorReader
{
    public static VisitorDetails Read(EventPayload payload, string userAgent, Place place) => new()
    {
        Browser = SafeText.Clean(payload.Browser ?? UserAgentReader.Browser(userAgent), FieldLengths.Browser),
        OperatingSystem = SafeText.Clean(payload.OperatingSystem ?? UserAgentReader.OperatingSystem(userAgent), FieldLengths.OperatingSystem),
        Device = SafeText.Clean(payload.Device ?? UserAgentReader.Device(userAgent, payload.Screen), FieldLengths.Device),
        Screen = SafeText.Clean(payload.Screen, FieldLengths.Screen),
        Language = SafeText.Clean(payload.Language, FieldLengths.Language),
        Country = SafeText.Clean(place.Country, FieldLengths.Country)?.ToUpperInvariant(),
        Region = SafeText.Clean(place.Region, FieldLengths.Region),
        City = SafeText.Clean(place.City, FieldLengths.City),
    };
}
