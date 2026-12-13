using Visibeam.Domain.Sharing;

namespace Visibeam.Domain.Tests.Sharing;

public sealed class FrameOriginTests
{
    [Theory]
    [InlineData("example.com", "https://example.com")]
    [InlineData(" https://Example.com/ ", "https://example.com")]
    [InlineData("http://localhost:3000", "http://localhost:3000")]
    [InlineData("https://example.com:443", "https://example.com")]
    [InlineData("https://მაღაზია.გე", "https://xn--lodaaxko2f.xn--node")]
    [InlineData("https://example.com/page", null)]
    [InlineData("https://example.com?x=1", null)]
    [InlineData("https://user@example.com", null)]
    [InlineData("https://example.com; script-src *", null)]
    [InlineData("https://*.example.com", null)]
    [InlineData("*", null)]
    [InlineData("'self'", null)]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("data:text/html,x", null)]
    [InlineData("", null)]
    public void Normalize_KeepsASchemeAHostAndAPortOnly(string input, string? expected) => Assert.Equal(expected, FrameOrigin.Normalize(input));

    [Fact]
    public void Token_CannotBeGuessedAndIsItsOwnNormalForm()
    {
        var tokens = Enumerable.Range(0, 200).Select(static _ => ShareToken.Create()).ToHashSet();

        Assert.Equal(200, tokens.Count);
        Assert.All(tokens, static token => Assert.Equal((28, token), (token.Length, ShareToken.Normalize(token))));
        Assert.True(ShareToken.RandomLength * Math.Log2(31) > 128);
    }
}
