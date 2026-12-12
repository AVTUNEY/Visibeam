using System.Net;
using System.Net.Sockets;
using Visibeam.Web.Icons;

namespace Visibeam.Web.Tests.Icons;

public sealed class GuardedConnectionsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("http://rebound.example/", "127.0.0.1")]
    [InlineData("http://mixed.example/", "93.184.215.14", "10.0.0.1")]
    [InlineData("http://nowhere.example/")]
    public async Task Host_WithAnyReservedAddressIsRefused(string address, params string[] resolved)
    {
        var connections = new GuardedConnections((_, _) => Task.FromResult(resolved.Select(IPAddress.Parse).ToArray()));

        await Assert.ThrowsAsync<HttpRequestException>(() => GetAsync(connections, address));
    }

    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://2130706433/")]
    [InlineData("http://0x7f.1/")]
    [InlineData("http://[::1]/")]
    [InlineData("http://[::ffff:169.254.169.254]/")]
    [InlineData("http://localhost/")]
    public async Task Literal_AddressesPassTheSameCheck(string address) =>
        await Assert.ThrowsAsync<HttpRequestException>(() => GetAsync(GuardedConnections.Standard, address));

    [Fact]
    public async Task Port_OtherThanTheWebIsNeverReached()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        await Assert.ThrowsAsync<HttpRequestException>(() => GetAsync(GuardedConnections.Standard, $"http://{listener.LocalEndpoint}/"));

        Assert.False(listener.Pending());
    }

    private static async Task GetAsync(GuardedConnections connections, string address)
    {
        using var client = new HttpMessageInvoker(connections.CreateHandler());
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        using var response = await client.SendAsync(request, Token);
    }
}
