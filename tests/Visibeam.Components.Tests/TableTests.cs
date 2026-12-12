using Bunit;
using Visibeam.Components.Controls;
using Visibeam.Components.Figures;

namespace Visibeam.Components.Tests;

public sealed class TableTests : BunitContext
{
    [Fact]
    public void DataTable_SaysHowItIsSortedAndLinksItsValues()
    {
        var table = Render(
            [new("Page", SortHref: "/by-page"), new("Visitors", true, "/by-visitors", TableSort.Descending), new("Change", true)],
            [new([new("/a<b>", "/filter"), new("10"), new("−2", Trend: TableTrend.Down)], 0.25)]);

        Assert.Equal([null, "descending", null], table.FindAll("thead th").Select(static header => header.GetAttribute("aria-sort")));
        Assert.Equal("/by-visitors", table.FindAll("thead a")[1].GetAttribute("href"));
        Assert.Equal("/a<b>", table.Find("tbody th[scope=row] a").TextContent);
        Assert.Equal("--fraction: 0.25", table.Find("tbody tr").GetAttribute("style"));
        Assert.Equal(2, table.FindAll("tbody td.number").Count);
        Assert.Equal("0", table.Find("[role=region]").GetAttribute("tabindex"));
    }

    [Fact]
    public void DataTable_KeepsItsHeadWhenEmpty()
    {
        var table = Render([new("Page")], []);

        Assert.Single(table.FindAll("thead th"));
        Assert.Equal("Nothing", table.Find(".none").TextContent);
    }

    [Fact]
    public void Pager_HasNoDeadLinks()
    {
        var pager = Render<VbPager>(parameters => parameters
            .Add(item => item.Label, "Pages").Add(item => item.Text, "1 to 50 of 60")
            .Add(item => item.PreviousText, "Previous").Add(item => item.NextText, "Next").Add(item => item.NextHref, "/2"));

        Assert.Equal("/2", Assert.Single(pager.FindAll("a")).GetAttribute("href"));
    }

    [Fact]
    public async Task Search_AnswersOnEnterWithTrimmedText()
    {
        var found = new List<string>();
        var search = Render<VbSearch>(parameters => parameters
            .Add(item => item.Id, "s").Add(item => item.Label, "Search").Add(item => item.ValueChanged, found.Add));

        _ = search.Find("input").InputAsync(new() { Value = " cups " });
        await search.Find("form").SubmitAsync();

        Assert.Equal("cups", found[0]);
        Assert.Equal("Search", search.Find("input").GetAttribute("aria-label"));
    }

    private IRenderedComponent<VbDataTable> Render(IReadOnlyList<TableColumn> columns, IReadOnlyList<TableRow> rows) =>
        Render<VbDataTable>(parameters => parameters
            .Add(item => item.Columns, columns).Add(item => item.Rows, rows).Add(item => item.Caption, "Pages").Add(item => item.EmptyText, "Nothing"));
}
