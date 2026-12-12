using Bunit;
using Visibeam.Components.Controls;
using Visibeam.Components.Figures;

namespace Visibeam.Components.Tests;

public sealed class FigureTests : BunitContext
{
    [Fact]
    public void RankList_IsATableWithSharesAndLinks()
    {
        var list = Render<VbRankList>(parameters => parameters
            .Add(item => item.Items, [new("/a", "10", "50%", 0.5, Href: "/x"), new("/b<script>", "1", "5%", 0.05)])
            .Add(item => item.Header, "Pages")
            .Add(item => item.Caption, "Pages")
            .Add(item => item.ValueHeader, "Visitors")
            .Add(item => item.ShareHeader, "Share")
            .Add(item => item.EmptyText, "Nothing"));

        var rows = list.FindAll("tbody tr");
        Assert.Equal("--fraction: 0.5", rows[0].GetAttribute("style"));
        Assert.Equal("/x", rows[0].QuerySelector("a")!.GetAttribute("href"));
        Assert.Null(rows[1].QuerySelector("a"));
        Assert.Equal("/b<script>", rows[1].QuerySelector(".name")!.TextContent);
    }

    [Fact]
    public void RankList_KeepsItsHeaderWhenEmpty()
    {
        var list = Render<VbRankList>(parameters => parameters
            .Add(item => item.Items, [])
            .Add(item => item.Header, "Pages")
            .Add(item => item.Caption, "Pages")
            .Add(item => item.ValueHeader, "Visitors")
            .Add(item => item.ShareHeader, "Share")
            .Add(item => item.EmptyText, "Nothing"));

        Assert.Contains("Pages", list.Markup, StringComparison.Ordinal);
        Assert.Equal("Nothing", list.Find(".none").TextContent);
    }

    [Fact]
    public void Readout_SetsUnitsApartAndSpeaksTheChange()
    {
        var readout = Render<VbReadout>(parameters => parameters
            .Add(item => item.Label, "Time per visit")
            .Add(item => item.Value, "2m 39s")
            .Add(item => item.Change, "−1.4%")
            .Add(item => item.ChangeDescription, "was 2m 41s")
            .Add(item => item.Href, "/x")
            .Add(item => item.IsCurrent, true));

        Assert.Equal(["m", "s"], readout.FindAll(".figure small").Select(static unit => unit.TextContent));
        Assert.Equal("was 2m 41s", readout.Find(".change .hidden-text").TextContent);
        Assert.Equal("true", readout.Find("a").GetAttribute("aria-current"));
    }

    [Theory]
    [InlineData("+12%", 1)]
    [InlineData("−1.4%", 1)]
    [InlineData("0%", 0)]
    public void Readout_PointsOnlyWhereSomethingChanged(string change, int arrows)
    {
        var readout = Render<VbReadout>(parameters => parameters
            .Add(item => item.Label, "Visits")
            .Add(item => item.Value, "4")
            .Add(item => item.Change, change)
            .Add(item => item.Href, "/x"));

        Assert.Equal(arrows, readout.FindAll(".change svg").Count);
    }

    [Fact]
    public void Field_ConnectsHintAndError()
    {
        var field = Render<VbField>(parameters => parameters
            .Add(item => item.Id, "name").Add(item => item.Name, "Name").Add(item => item.Label, "Name")
            .Add(item => item.Hint, "Hint").Add(item => item.Error, "Wrong"));

        Assert.Equal("name-hint name-error", field.Find("input").GetAttribute("aria-describedby"));
        Assert.Equal("true", field.Find("input").GetAttribute("aria-invalid"));
    }
}
