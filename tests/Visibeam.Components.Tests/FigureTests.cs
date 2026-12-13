using Bunit;
using Visibeam.Components.Charts;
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
        Assert.Null(list.Find("table").GetAttribute("data-long"));
        Assert.Equal("--fraction: 0.5", rows[0].GetAttribute("style"));
        Assert.Equal("/x", rows[0].QuerySelector("a")!.GetAttribute("href"));
        Assert.Null(rows[1].QuerySelector("a"));
        Assert.Equal("/b<script>", rows[1].QuerySelector(".name")!.TextContent);
    }

    [Fact]
    public void Readout_ShowsANoteWithItsMark()
    {
        var readout = Render<VbReadout>(parameters => parameters
            .Add(item => item.Label, "LCP")
            .Add(item => item.Value, "2.4 s")
            .Add(item => item.Note, "Good")
            .Add(item => item.NoteIcon, IconName.Check));

        Assert.Equal("Good", readout.Find(".note").TextContent.Trim());
        Assert.NotNull(readout.Find(".note svg"));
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

    [Fact]
    public void Field_WithSeveralLinesIsATextarea()
    {
        var field = Render<VbField>(parameters => parameters
            .Add(item => item.Id, "note").Add(item => item.Name, "note").Add(item => item.Label, "Note").Add(item => item.Lines, 3).Add(item => item.Value, "<b>"));

        Assert.Equal("<b>", field.Find("textarea#note").GetAttribute("value"));
        Assert.Empty(field.FindAll("input"));
    }

    [Fact]
    public void Check_TellsWhatWasChosen()
    {
        var chosen = true;
        var check = Render<VbCheck>(parameters => parameters
            .Add(item => item.Id, "all").Add(item => item.Label, "All day").Add(item => item.Value, true).Add(item => item.ValueChanged, value => chosen = value));

        check.Find("input").Change(false);

        Assert.False(chosen);
    }

    [Fact]
    public void Sparkline_ReachesFromTheFloorToTheTop()
    {
        var spark = Render<VbSparkline>(parameters => parameters.Add(item => item.Values, [0, 10, 5]));
        var empty = Render<VbSparkline>(parameters => parameters.Add(item => item.Values, []));

        Assert.Equal("M0 26 L60 2 L120 14", spark.Find(".line").GetAttribute("d"));
        Assert.Equal("", empty.Find(".line").GetAttribute("d"));
    }

    [Fact]
    public void RankList_MakesRoomForAmounts()
    {
        var list = Render<VbRankList>(parameters => parameters
            .Add(item => item.Items, [new("purchase", "€40,804.40", "100%", 1) { Second = "165" }])
            .Add(item => item.Header, "Events")
            .Add(item => item.Caption, "Events")
            .Add(item => item.ValueHeader, "Revenue")
            .Add(item => item.SecondHeader, "Orders")
            .Add(item => item.HasLongValues, true)
            .Add(item => item.ShareHeader, "Share")
            .Add(item => item.EmptyText, "Nothing"));

        Assert.Equal("true", list.Find("table").GetAttribute("data-long"));
        Assert.Equal(["€40,804.40", "165", "100%"], list.FindAll("td").Select(static cell => cell.TextContent));
    }
}
