using Visibeam.Domain.Sites;

namespace Visibeam.Domain.Tests.Sites;

public sealed class SiteDomainTests
{
    [Theory]
    [InlineData("shop.example", "shop.example")]
    [InlineData(" https://Shop.Example/path?x=1 ", "shop.example")]
    [InlineData("localhost:3000", "localhost")]
    [InlineData("მაღაზია.გე", "xn--lodaaxko2f.xn--node")]
    [InlineData("", null)]
    [InlineData("shop", null)]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("https://user:pass@shop.example", null)]
    public void Normalize_KeepsTheHostOnly(string input, string? expected) => Assert.Equal(expected, SiteDomain.Normalize(input));
}
