using System.Net;
using System.Net.Sockets;

namespace Visibeam.Web.Icons;

internal sealed class GuardedConnections(Func<string, CancellationToken, Task<IPAddress[]>> resolve)
{
    private const int MaxHeaderKilobytes = 16;

    private static readonly TimeSpan _connectTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan _connectionLifetime = TimeSpan.FromMinutes(1);
    private static readonly int[] _ports = [80, 443];

    public static GuardedConnections Standard { get; } = new(static (host, cancellationToken) => Dns.GetHostAddressesAsync(host, cancellationToken));

    public SocketsHttpHandler CreateHandler() => new()
    {
        UseProxy = false,
        UseCookies = false,
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.None,
        ActivityHeadersPropagator = null,
        ConnectTimeout = _connectTimeout,
        PooledConnectionLifetime = _connectionLifetime,
        MaxResponseDrainSize = 0,
        MaxResponseHeadersLength = MaxHeaderKilobytes,
        ConnectCallback = (context, cancellationToken) => ConnectAsync(context.DnsEndPoint, cancellationToken),
    };

    private async ValueTask<Stream> ConnectAsync(DnsEndPoint target, CancellationToken cancellationToken)
    {
        if (!_ports.Contains(target.Port))
        {
            throw new HttpRequestException("The port is not allowed.");
        }

        var addresses = await resolve(target.Host, cancellationToken);
        if (addresses.Length == 0 || !addresses.All(PublicAddresses.Includes))
        {
            throw new HttpRequestException("The host does not have only public addresses.");
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, target.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
