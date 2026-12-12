using System.Net;

namespace Visibeam.Ingestion.Enrichment;

public sealed class ClientAddressResolver(NetworkList trustedProxies)
{
    public IPAddress? Resolve(IPAddress? peer, string? forwardedChain)
    {
        if (peer is null || string.IsNullOrEmpty(forwardedChain) || !trustedProxies.Contains(peer))
        {
            return Normalize(peer);
        }

        var client = peer;
        var remaining = forwardedChain.AsSpan();
        while (!remaining.IsEmpty)
        {
            var separator = remaining.LastIndexOf(',');
            if (!TryParseHop(remaining[(separator + 1)..].Trim(), out var hop))
            {
                break;
            }

            client = hop;
            if (!trustedProxies.Contains(hop))
            {
                break;
            }

            remaining = separator < 0 ? [] : remaining[..separator];
        }

        return Normalize(client);
    }

    public bool IsTrusted(IPAddress? peer) => peer is not null && trustedProxies.Contains(peer);

    private static bool TryParseHop(ReadOnlySpan<char> value, out IPAddress hop)
    {
        if (IPAddress.TryParse(value, out var address))
        {
            hop = address;
            return true;
        }

        if (IPEndPoint.TryParse(value, out var endpoint))
        {
            hop = endpoint.Address;
            return true;
        }

        hop = IPAddress.None;
        return false;
    }

    private static IPAddress? Normalize(IPAddress? address) => address?.IsIPv4MappedToIPv6 == true ? address.MapToIPv4() : address;
}
