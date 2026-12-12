using Visibeam.Analytics.Lists;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Overview;

namespace Visibeam.Web.Tests;

public sealed class OverviewAddressTests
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
            Metric = HeadlineMetric.Views,
            PageList = ListKind.Titles,
            PlaceList = ListKind.Cities,
            Filters =
            [
                new(FilterField.Path, FilterOperator.Is, ["/a,b:c", "/ღ?&=#"]),
                new(FilterField.Country, FilterOperator.IsNot, ["GE"]),
            ],
        };

        Assert.Equivalent(address, OverviewAddress.Parse(new Uri("http://localhost" + address.Url)), strict: true);
    }

    [Theory]
    [InlineData("?range=nonsense&compare=x&show=y&pages=channels")]
    [InlineData("?f=path&f=password:is:x&f=3:is:x&f=path:is:&f=path:drop:x")]
    public void Parse_FallsBackWhenTheAddressWasEditedByHand(string query) => Assert.Equal(Page, Parse(query).Url);

    [Theory]
    [InlineData("/w/a?x=1", "/w/a?x=1")]
    [InlineData(null, "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("/a\r\nSet-Cookie: x", "/")]
    public void Redirects_StayOnThisSite(string? target, string expected) => Assert.Equal(expected, Paths.Local(target));

    private static OverviewAddress Parse(string query) => OverviewAddress.Parse(new Uri($"http://localhost{Page}{query}"));
}
