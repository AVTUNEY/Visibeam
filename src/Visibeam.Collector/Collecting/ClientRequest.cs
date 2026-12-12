using System.Net;
using Visibeam.Ingestion;
using Visibeam.Ingestion.Enrichment;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Collector.Collecting;

internal sealed class ClientRequest(ClientAddressResolver addresses, CollectionOptions options)
{
    private const string DefaultHeader = "X-Forwarded-For";

    private readonly string _header = options.ClientAddressHeader ?? DefaultHeader;

    public RequestOrigin Origin(HttpContext context)
    {
        var address = addresses.Resolve(context.Connection.RemoteIpAddress, context.Request.Headers[_header]);
        var place = options.AcceptPlaceHeaders && addresses.IsTrusted(context.Connection.RemoteIpAddress) ? EdgePlaces.Read(context.Request.Headers) : null;
        return new(address ?? IPAddress.None, context.Request.Headers.UserAgent, place);
    }
}
