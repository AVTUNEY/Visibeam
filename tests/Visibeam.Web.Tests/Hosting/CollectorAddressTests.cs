using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Tests.Hosting;

public sealed class CollectorAddressTests
{
    [Theory]
    [InlineData(SiteKind.Link, null, "https://collect.example/q/spring")]
    [InlineData(SiteKind.Link, "https://go.example/", "https://go.example/q/spring")]
    [InlineData(SiteKind.Pixel, "https://go.example/", "https://collect.example/p/spring")]
    public void Links_CanHaveTheirOwnDomain(SiteKind kind, string? linksUrl, string expected)
    {
        var collector = new CollectorAddress { PublicUrl = "https://collect.example/", LinksUrl = linksUrl };

        Assert.Equal(expected, collector.Of(new Site { Kind = kind, Name = "Spring", Domain = "", Slug = "spring" }));
    }
}
