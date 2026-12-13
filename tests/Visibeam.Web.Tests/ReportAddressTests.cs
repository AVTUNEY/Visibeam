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

    [Fact]
    public void Replace_KeepsThePlaceOfTheFilterAndNeverRepeatsOne()
    {
        var address = Parse("?f=path:is:a&f=title:is:b&f=path:is:c&p=event:text:is:plan:pro&p=event:text:is:plan:free");

        var changed = address.Replace(Parse("?f=title:is:b").Filters.Fields[0], new(FilterField.Title, FilterOperator.IsNot, ["b", "d"]));
        var merged = address.Replace(address.Filters.Fields[0], address.Filters.Fields[2]);
        var property = address.Replace(address.Filters.Properties[0], address.Filters.Properties[1]);

        Assert.Equal("path:is:a title:not:b,d path:is:c", string.Join(' ', changed.Filters.Fields.Select(FilterCode.Format)));
        Assert.Equal("path:is:c title:is:b", string.Join(' ', merged.Filters.Fields.Select(FilterCode.Format)));
        Assert.Equal("free", Assert.Single(property.Filters.Properties).Value);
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
