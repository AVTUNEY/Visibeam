using System.Net;
using Visibeam.Ingestion.Enrichment;

namespace Visibeam.Ingestion.Tests.Enrichment;

public sealed class ClientAddressResolverTests
{
    private readonly ClientAddressResolver _resolver = new(new NetworkList(["10.0.0.0/8", "::1/128"]));

    [Theory]
    [InlineData("203.0.113.9", "198.51.100.1", "203.0.113.9")]
    [InlineData("10.0.0.5", "198.51.100.1", "198.51.100.1")]
    [InlineData("10.0.0.5", "1.1.1.1, 198.51.100.1, 10.0.0.9", "198.51.100.1")]
    [InlineData("10.0.0.5", "198.51.100.1:4711", "198.51.100.1")]
    [InlineData("10.0.0.5", "[2001:db8::1]:4711", "2001:db8::1")]
    [InlineData("10.0.0.5", "nonsense", "10.0.0.5")]
    [InlineData("10.0.0.5", null, "10.0.0.5")]
    [InlineData("::ffff:10.0.0.5", "198.51.100.1", "198.51.100.1")]
    public void Resolve_BelievesOnlyTrustedProxies(string peer, string? forwarded, string expected) =>
        Assert.Equal(IPAddress.Parse(expected), _resolver.Resolve(IPAddress.Parse(peer), forwarded));
}
