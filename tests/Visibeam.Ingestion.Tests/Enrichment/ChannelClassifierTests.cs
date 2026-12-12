using Visibeam.Domain.Events;
using Visibeam.Ingestion.Enrichment;

namespace Visibeam.Ingestion.Tests.Enrichment;

public sealed class ChannelClassifierTests
{
    [Theory]
    [InlineData(null, null, null, Channel.Unknown)]
    [InlineData("a=1", null, null, Channel.Unknown)]
    [InlineData("gclid=1", "google.com", null, Channel.PaidAds)]
    [InlineData("fbclid=1", "facebook.com", null, Channel.OrganicSocial)]
    [InlineData(null, "google.com", null, Channel.OrganicSearch)]
    [InlineData("utm_medium=ppc", "bing.com", "ppc", Channel.PaidSearch)]
    [InlineData(null, "chatgpt.com", null, Channel.Assistant)]
    [InlineData(null, "gemini.google.com", null, Channel.Assistant)]
    [InlineData(null, "mail.yahoo.com", null, Channel.Email)]
    [InlineData(null, "mail.google.com", null, Channel.Email)]
    [InlineData(null, "search.yahoo.com", null, Channel.OrganicSearch)]
    [InlineData(null, "grok.com", null, Channel.Assistant)]
    [InlineData("gbraid=1", null, null, Channel.PaidAds)]
    [InlineData("utm_medium=Email", null, "Email", Channel.Email)]
    [InlineData(null, "m.youtube.com", null, Channel.OrganicVideo)]
    [InlineData(null, "amazon.de", null, Channel.OrganicShopping)]
    [InlineData("utm_medium=affiliate", "blog.example", "affiliate", Channel.Affiliate)]
    [InlineData("utm_medium=sms", null, "sms", Channel.Sms)]
    [InlineData(null, "blog.example", null, Channel.Referral)]
    public void Classify_FollowsTheRulesInOrder(string? query, string? referrer, string? medium, Channel expected) =>
        Assert.Equal(expected, ChannelClassifier.Classify(query, referrer, source: null, medium));

    [Theory]
    [InlineData("target.com", Channel.OrganicShopping)]
    [InlineData("netflix.com", Channel.Referral)]
    [InlineData("notgoogle.com", Channel.Referral)]
    [InlineData("l.x.com", Channel.OrganicSocial)]
    public void Classify_MatchesWholeDomainLabels(string referrer, Channel expected) =>
        Assert.Equal(expected, ChannelClassifier.Classify(null, referrer, null, null));

    [Fact]
    public void Classify_MatchesWholeParameterNames()
    {
        Assert.Equal(Channel.Referral, ChannelClassifier.Classify("raid=1", "blog.example", null, null));
        Assert.Equal(Channel.PaidAds, ChannelClassifier.Classify("raid=1&aid=2", "blog.example", null, null));
    }
}
