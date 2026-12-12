using Visibeam.Analytics.Properties;
using Visibeam.Domain.Events;
using Visibeam.Web.Features.Events;
using Visibeam.Web.Features.Properties;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Tests;

public sealed class PropertyChoicesTests
{
    [Theory]
    [InlineData("price", PropertyKind.Number)]
    [InlineData("a.b/c&d=<script>", PropertyKind.Text)]
    [InlineData("ფასი", PropertyKind.List)]
    public void Property_SurvivesTheAddress(string name, PropertyKind kind)
    {
        var key = new PropertyKey(name, kind);

        Assert.Equal(key, new PropertyChoices(Parse(new PropertyChoices(Parse("/x")).Of(key).Url)).Property);
    }

    [Theory]
    [InlineData("/x")]
    [InlineData("/x?property=price")]
    [InlineData("/x?property=2.price")]
    [InlineData("/x?property=secret.price")]
    [InlineData("/x?property=.price")]
    public void Property_IsNothingWhenTheAddressWasEditedByHand(string url) => Assert.Null(new PropertyChoices(Parse(url)).Property);

    [Fact]
    public void ANewEvent_ForgetsWhatWasChosenForTheLastOne()
    {
        var address = Parse("/x?range=7d&event=buy&property=text.colour&value=red&rows=3&page=4&search=b&show=visitors");

        Assert.Equal("/x?range=7d&event=sell&show=visitors", new EventChoices(address).Of("sell").Url);
        Assert.Equal("/x?range=7d&show=visitors", new EventChoices(address).Of((string?)null).Url);
    }

    [Theory]
    [InlineData("/x", 1)]
    [InlineData("/x?page=7", 7)]
    [InlineData("/x?page=-7", 1)]
    [InlineData("/x?page=99999999999", 1)]
    public void Page_IsAlwaysAPossibleNumber(string url, int page) => Assert.Equal(page, new EventChoices(Parse(url)).Page);

    private static ReportAddress Parse(string url) => ReportAddress.Parse(new Uri($"http://localhost{url}"));
}
