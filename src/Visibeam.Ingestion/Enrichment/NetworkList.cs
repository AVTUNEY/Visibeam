using System.Net;

namespace Visibeam.Ingestion.Enrichment;

public sealed class NetworkList(IEnumerable<string> entries)
{
    private const int BitsPerByte = 8;

    private readonly IPNetwork[] _networks = [.. entries.Select(Parse)];

    public bool Contains(IPAddress address)
    {
        var candidate = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        foreach (var network in _networks)
        {
            if (network.Contains(candidate))
            {
                return true;
            }
        }

        return false;
    }

    private static IPNetwork Parse(string entry)
    {
        if (entry.Contains('/', StringComparison.Ordinal))
        {
            return IPNetwork.Parse(entry);
        }

        var address = IPAddress.Parse(entry);
        return new(address, address.GetAddressBytes().Length * BitsPerByte);
    }
}
