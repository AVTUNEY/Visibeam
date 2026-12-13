using Visibeam.Domain.Sites;

namespace Visibeam.Domain.Tests.Sites;

public sealed class LinkDestinationTests
{
    [Theory]
    [InlineData("https://shop.example/sale?a=1#top", "https://shop.example/sale?a=1#top", "shop.example")]
    [InlineData(" http://Shop.Example ", "http://shop.example/", "shop.example")]
    [InlineData("shop.example/sale", "https://shop.example/sale", "shop.example")]
    [InlineData("https://ბაზარი.example/ფასი", "https://xn--lodabvl1c.example/%E1%83%A4%E1%83%90%E1%83%A1%E1%83%98", "xn--lodabvl1c.example")]
    [InlineData("https://shop.example:8443/a b", "https://shop.example:8443/a%20b", "shop.example")]
    public void Address_IsKeptInAFormThatFitsAHeader(string input, string url, string host) =>
        Assert.Equal(new LinkDestination(url, host), LinkDestination.Parse(input));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("javascript:alert(1)")]
    [InlineData("javascript://shop.example/%0aalert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("ftp://shop.example/file")]
    [InlineData("file:///etc/passwd")]
    [InlineData("mailto:ada@shop.example")]
    [InlineData("https://shop.example@evil.example/")]
    [InlineData("https://shop.example/\r\nSet-Cookie: a=b")]
    [InlineData("/relative")]
    public void Everything_ThatIsNotAPlainWebAddressIsRefused(string? input) => Assert.Null(LinkDestination.Parse(input));

    [Fact]
    public void Address_ThatIsTooLongIsRefused() =>
        Assert.Null(LinkDestination.Parse($"https://shop.example/{new string('a', LinkDestination.LongestLength)}"));
}
