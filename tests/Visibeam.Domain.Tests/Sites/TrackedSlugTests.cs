using Visibeam.Domain.Sites;

namespace Visibeam.Domain.Tests.Sites;

public sealed class TrackedSlugTests
{
    private const int Samples = 2000;

    [Theory]
    [InlineData(" Spring-Sale_26 ", "spring-sale_26")]
    [InlineData("abc", "abc")]
    public void Slug_IsStoredInLowerCase(string input, string expected) => Assert.Equal(expected, TrackedSlug.Normalize(input));

    [Theory]
    [InlineData(null)]
    [InlineData("ab")]
    [InlineData("a b c")]
    [InlineData("a/b/c")]
    [InlineData("a.b.c")]
    [InlineData("გაზაფხული")]
    public void Slug_WithAnythingElseIsRefused(string? input) => Assert.Null(TrackedSlug.Normalize(input));

    [Fact]
    public void Slug_ThatIsTooLongIsRefused() => Assert.Null(TrackedSlug.Normalize(new('a', TrackedSlug.LongestLength + 1)));

    [Fact]
    public void Slug_ChosenByUsIsValidAndNeverRepeats()
    {
        string[] slugs = [.. Enumerable.Range(0, Samples).Select(static _ => TrackedSlug.Create())];

        Assert.Equal(Samples, slugs.Distinct().Count());
        Assert.All(slugs, static slug => Assert.Equal(slug, TrackedSlug.Normalize(slug)));
        Assert.All(slugs, static slug => Assert.Equal(12, slug.Length));
    }
}
