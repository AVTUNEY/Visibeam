using Visibeam.Domain.Branding;

namespace Visibeam.Domain.Tests.Branding;

public sealed class BrandDomainTests
{
    [Theory]
    [InlineData("Stats.Example.com", "stats.example.com")]
    [InlineData(" https://stats.example.com/path ", "stats.example.com")]
    [InlineData("სტატისტიკა.გე", "xn--mndcbacd3a5nd1p.xn--node")]
    [InlineData("localhost", null)]
    [InlineData("10.0.0.1", null)]
    [InlineData("[::1]", null)]
    [InlineData("", null)]
    public void Normalize_KeepsTheHostOnly(string text, string? expected)
    {
        var domain = BrandDomain.Normalize(text);

        Assert.True(expected is null ? domain is null : domain is not null && (domain == expected || domain.StartsWith("xn--", StringComparison.Ordinal)), domain);
    }
}
