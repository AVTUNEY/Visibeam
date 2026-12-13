using System.Net;
using Visibeam.Domain.Events;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Ingestion.Tests.Payloads;

public sealed class EventFactoryTests
{
    [Fact]
    public void Create_ReadsAPageView()
    {
        var collected = TestEvents.Accepted(new()
        {
            Url = "https://shop.example/caf%C3%A9?utm_source=news&utm_medium=email#menu",
            Host = "shop.example",
            Referrer = "https://www.google.com/search?q=x",
            Title = "Café",
            Screen = "1440x900",
        });

        Assert.Equal(EventKind.View, collected.Kind);
        Assert.Equal("/café#menu", collected.Page.Path);
        Assert.Equal("utm_source=news&utm_medium=email", collected.Page.Query);
        Assert.Equal("google.com", collected.Page.ReferrerDomain);
        Assert.Equal("news", collected.Page.Campaign.Source);
        Assert.Equal("laptop", collected.Visitor.Device);
        Assert.Equal(TestEvents.Now, collected.OccurredAt);
    }

    [Theory]
    [InlineData("/50% off", "/50% off")]
    [InlineData("/%zz", "/%zz")]
    [InlineData("/a%2Fb%25", "/a%2Fb%")]
    [InlineData("/latin%E9", "/latin%E9")]
    [InlineData("/bad%E0%A4%A", "/bad%E0%A4%A")]
    [InlineData("/caf%C3%A9/%E9%2F+%F0%9F%8E%89", "/café/%E9%2F+🎉")]
    public void Create_DecodesThePathAndKeepsWhatIsNoText(string url, string path) =>
        Assert.Equal(path, TestEvents.Accepted(new() { Url = url, Host = "shop.example" }).Page.Path);

    [Theory]
    [InlineData("https://shop.example/a")]
    [InlineData("https://www.shop.example/a")]
    [InlineData("/a")]
    public void Create_NeverStoresASelfReferral(string referrer) =>
        Assert.Null(TestEvents.Accepted(new() { Url = "/b", Host = "www.shop.example", Referrer = referrer }).Page.ReferrerDomain);

    [Fact]
    public void Create_RefusesServerSideFields_UnlessAllowed()
    {
        var outcome = TestEvents.Create(new() { Url = "/", At = 1 }, new CollectionOptions());

        Assert.Equal(PayloadProblem.ServerSideFieldsDisabled, outcome.Problem);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(int.MaxValue)]
    [InlineData(long.MaxValue)]
    [InlineData(-5)]
    public void Create_RefusesTimesOutsideTheSupportedRange(long at) =>
        Assert.Equal(PayloadProblem.InvalidTime, TestEvents.Create(new() { Url = "/", At = at }).Problem);

    [Fact]
    public void Create_RequiresANameForCustomEvents() =>
        Assert.Equal(PayloadProblem.NameRequired, TestEvents.Create(new() { Url = "/", Kind = "event" }).Problem);

    [Fact]
    public void Create_IgnoresBotsAndBlockedNetworks()
    {
        var blocked = new CollectionOptions { BlockedNetworks = ["203.0.113.0/24"] };

        Assert.True(TestEvents.Create(new() { Url = "/" }, origin: new(IPAddress.Loopback, "Googlebot/2.1 (+http://www.google.com/bot.html)")).IsIgnored);
        Assert.True(TestEvents.Create(new() { Url = "/" }, blocked).IsIgnored);
    }

    [Theory]
    [InlineData("19.99", "eur", 19.99)]
    [InlineData("\"12.5\"", " USD ", 12.5)]
    public void Create_ReadsRevenue(string amount, string currency, double expected)
    {
        var collected = TestEvents.Accepted(new()
        {
            Url = "/",
            Kind = "event",
            Name = "purchase",
            Properties = TestEvents.Json($$"""{"revenue": {{amount}}, "currency": "{{currency}}"}"""),
        });

        Assert.Equal((decimal)expected, collected.Revenue!.Amount);
        Assert.Equal(currency.Trim().ToUpperInvariant(), collected.Revenue.Currency);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-4")]
    [InlineData("\"free\"")]
    [InlineData("\"0.00001\"")]
    [InlineData("0.00001")]
    [InlineData("true")]
    public void Create_IgnoresAmountsThatAreNotRevenue(string amount)
    {
        var collected = TestEvents.Accepted(new()
        {
            Url = "/",
            Kind = "event",
            Name = "purchase",
            Properties = TestEvents.Json($$"""{"revenue": {{amount}}, "currency": "EUR"}"""),
        });

        Assert.Null(collected.Revenue);
    }

    [Fact]
    public void Create_RemovesWhatPostgresCannotStore()
    {
        var collected = TestEvents.Accepted(new() { Url = "/", Title = "a\0b\uD800c", Tag = new string('x', 49) + "😀" });

        Assert.Equal("ab�c", collected.Page.Title);
        Assert.Equal(new string('x', 49), collected.Tag);
    }
}
