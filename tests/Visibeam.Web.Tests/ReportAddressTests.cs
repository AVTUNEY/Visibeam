using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Tests;

public sealed class ReportAddressTests
{
    private const string Page = "/w/acme/0";

    [Fact]
    public void Url_IsShortForTheStandardView() => Assert.Equal(Page, Parse("").Url);

    [Fact]
    public void Url_RestoresTheWholeView()
    {
        var address = Parse("") with
        {
            Range = RangeSelection.Parse("2026-01-01..2026-01-31")!,
            Comparison = ComparisonKind.YearBefore,
            Filters = new()
            {
                Fields = [new(FilterField.Path, FilterOperator.Is, ["/a,b:c", "/ღ?&=#"]), new(FilterField.EntryPage, FilterOperator.DoesNotMatch, ["^/x"])],
                Properties = [new(PropertyOwner.Event, "a:b", PropertyKind.Number, PropertyOperator.AtLeast, "1.5")],
                MatchAny = true,
                ExcludeBounces = true,
            },
            Segment = Guid.Parse("10000000-0000-0000-0000-000000000001"),
            Cohort = Guid.Parse("20000000-0000-0000-0000-000000000002"),
            Choices = new(StringComparer.Ordinal) { ["pages"] = "titles" },
        };

        Assert.Equivalent(address, ReportAddress.Parse(new Uri("http://localhost" + address.Url)), strict: true);
    }

    [Theory]
    [InlineData("?range=nonsense&compare=x&segment=1&match=some&bounces=x")]
    [InlineData("?f=path&f=password:is:x&f=3:is:x&f=path:is:&f=path:drop:x&p=event:number:above:x:y")]
    public void Parse_FallsBackWhenTheAddressWasEditedByHand(string query) => Assert.Equal(Page, Parse(query).Url);

    [Theory]
    [InlineData("/w/a?x=1", "/w/a?x=1")]
    [InlineData(null, "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("/a\r\nSet-Cookie: x", "/")]
    public void Redirects_StayOnThisSite(string? target, string expected) => Assert.Equal(expected, Paths.Local(target));

    private static ReportAddress Parse(string query) => ReportAddress.Parse(new Uri($"http://localhost{Page}{query}"));
}
