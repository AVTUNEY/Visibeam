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
}
