using Bunit;
using Visibeam.Components.Charts;
using Visibeam.Components.Controls;
using Visibeam.Components.Figures;

namespace Visibeam.Components.Tests;

public sealed class TableTests : BunitContext
{
    [Fact]
    public void Table_IsNamedAndKeepsHeadAndBodyApart()
    {
        var table = Render<VbTable>(parameters => parameters
            .Add(item => item.Caption, "Sessions")
            .Add(item => item.Head, "<th>Visitor</th>")
            .Add(item => item.Body, "<tr><td>ada</td></tr>"));

        Assert.Equal("Sessions", table.Find("caption").TextContent);
        Assert.Equal("Visitor", table.Find("thead tr th").TextContent);
        Assert.Equal("ada", table.Find("tbody tr td").TextContent);
    }

    [Fact]
    public void Pager_OffersOnlyPagesThatExist()
    {
        var pager = Render<VbPager>(parameters => parameters
            .Add(item => item.Label, "Pages")
            .Add(item => item.Summary, "1 to 25 of 60")
            .Add(item => item.PreviousText, "Newer")
            .Add(item => item.NextText, "Older")
            .Add(item => item.NextHref, "/next"));

        Assert.Equal("/next", Assert.Single(pager.FindAll("a")).GetAttribute("href"));
    }

    [Fact]
    public void HourGrid_ShowsTheSameNumbersAsItsTable()
    {
        var grid = Render<VbHourGrid>(parameters => parameters
            .Add(item => item.Rows, [Row("Monday", "Mon", 0), Row("Tuesday", "Tue", 12)])
            .Add(item => item.Description, "Visitors by hour")
            .Add(item => item.TableLabel, "Show as a table")
            .Add(item => item.HourHeader, "Hour"));

        var cells = grid.FindAll(".hour");
        Assert.Equal(48, cells.Count);
        Assert.Equal("true", cells[0].GetAttribute("data-empty"));
        Assert.Equal("--fraction: 0.5", cells[24].GetAttribute("style"));
        Assert.Equal(["0", "12"], grid.FindAll("tbody tr")[0].QuerySelectorAll("td").Select(static cell => cell.TextContent));
        Assert.Equal("Visitors by hour", grid.Find("[role=img]").GetAttribute("aria-label"));
    }

    [Fact]
    public void Readout_WithoutAnAddressIsNotALink()
    {
        var readout = Render<VbReadout>(parameters => parameters.Add(item => item.Label, "Visits").Add(item => item.Value, "4"));

        Assert.Empty(readout.FindAll("a"));
        Assert.Empty(readout.FindAll(".change"));
    }

    [Fact]
    public async Task Visibility_TellsWhenThePageIsHidden()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        bool? isVisible = null;
        var visibility = Render<VbVisibility>(parameters => parameters.Add(item => item.Changed, value => isVisible = value));

        await visibility.Instance.ReportAsync(false);

        Assert.False(isVisible);
    }

    private static HourGridRow Row(string day, string shortDay, int visitors) =>
        new(day, shortDay, [.. Enumerable.Range(0, 24).Select(hour => new HourGridCell($"{hour:00}:00", $"{visitors}", visitors / 24.0))]);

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
            .Add(item => item.Label, "Pages").Add(item => item.Summary, "1 to 50 of 60")
            .Add(item => item.PreviousText, "Previous").Add(item => item.NextText, "Next").Add(item => item.NextHref, "/2"));

        Assert.Equal("/2", Assert.Single(pager.FindAll("a")).GetAttribute("href"));
    }

    private IRenderedComponent<VbDataTable> Render(IReadOnlyList<TableColumn> columns, IReadOnlyList<TableRow> rows) =>
        Render<VbDataTable>(parameters => parameters
            .Add(item => item.Columns, columns).Add(item => item.Rows, rows).Add(item => item.Caption, "Pages").Add(item => item.EmptyText, "Nothing"));
}
