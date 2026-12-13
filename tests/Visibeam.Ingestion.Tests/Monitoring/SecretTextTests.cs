using Visibeam.Ingestion.Monitoring;

namespace Visibeam.Ingestion.Tests.Monitoring;

public sealed class SecretTextTests
{
    [Theory]
    [InlineData("GET https://api.example/me?session=abc123&x=9 failed", "GET https://api.example/me?session=[hidden]&x=[hidden] failed")]
    [InlineData("at load (https://a.example/app.js?v=77:12:34)", "at load (https://a.example/app.js?v=[hidden]:12:34)")]
    [InlineData("https://ada:pw@a.example/x", "https://[hidden]@a.example/x")]
    [InlineData("mail ada.l+x@mail.example.com now", "mail [email] now")]
    [InlineData("Authorization: Bearer abcdef123456", "Authorization: Bearer [hidden]")]
    [InlineData("{\"password\":\"hunter two\",\"a\":1}", "{\"password\":[hidden],\"a\":1}")]
    [InlineData("api_key=12ab; next", "api_key=[hidden]; next")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjM0In0.c2lnbmF0dXJl", "[token]")]
    [InlineData("key sk_live_0123456789abcdef", "key [token]")]
    [InlineData("0123456789abcdef0123456789abcdef", "[token]")]
    [InlineData("card 4111 1111 1111 1111.", "card [number].")]
    [InlineData("Cannot read properties of undefined (reading 'price')", "Cannot read properties of undefined (reading 'price')")]
    [InlineData("at renderTheWholeShoppingCartWithAllOfItsItems", "at renderTheWholeShoppingCartWithAllOfItsItems")]
    [InlineData("load@https://a.example/app.js:1:2", "load@https://a.example/app.js:1:2")]
    public void Clean_HidesSecretsAndKeepsTheRest(string text, string expected) => Assert.Equal(expected, SecretText.Clean(text, 2000));

    [Fact]
    public void Clean_GivesTheSameWhenItRunsTwice()
    {
        const string Text = "https://a.example/?token=1&b=2 Basic abcdefgh password: x";

        var once = SecretText.Clean(Text, 2000);

        Assert.Equal(once, SecretText.Clean(once, 2000));
    }

    [Fact]
    public void Clean_DropsAWordThatTheLimitCutsInTwo()
    {
        Assert.Equal("sent to ", SecretText.Clean("sent to ada@mail.example", 12));
        Assert.Equal("[hidden]", SecretText.Clean(new string('a', 100), 50));
    }

    [Theory]
    [InlineData('a')]
    [InlineData('1')]
    [InlineData('=')]
    [InlineData('-')]
    [InlineData('?')]
    [InlineData('@')]
    [InlineData('.')]
    public void Clean_StaysFastForHostileText(char repeated)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();

        SecretText.Clean(new string(repeated, 16_000), 16_000);

        Assert.InRange(watch.ElapsedMilliseconds, 0, 2_000);
    }
}
