using System.Net;
using System.Net.Sockets;

namespace Visibeam.Web.Hosting;

internal static class AddressKey
{
    private const int NetworkBytes = 8;

    public static string Of(IPAddress? address) =>
        address is { AddressFamily: AddressFamily.InterNetworkV6, IsIPv4MappedToIPv6: false }
            ? Convert.ToHexString(address.GetAddressBytes().AsSpan(0, NetworkBytes))
            : $"{address?.MapToIPv4()}";
}
