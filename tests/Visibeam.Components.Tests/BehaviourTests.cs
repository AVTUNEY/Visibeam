using Bunit;
using Visibeam.Components.Charts;
using Visibeam.Components.Figures;

namespace Visibeam.Components.Tests;

public sealed class BehaviourTests : BunitContext
{
    [Fact]
    public void StepBars_SayTheLossBetweenSteps()
    {
        var bars = Render<VbStepBars>(parameters => parameters.Add(item => item.Label, "Funnel").Add(
            item => item.Steps, [new("/", "10", "100%", 1), new("<b>buy</b>", "4", "40%", 0.4) { Loss = "6 left, 60%", Wait = "Median 3m", IsEvent = true }]));

        Assert.Equal("Funnel", bars.Find("ol").GetAttribute("aria-label"));
        Assert.Equal(["/", "<b>buy</b>"], bars.FindAll(".name").Select(static name => name.TextContent));
        Assert.Contains("6 left, 60%", Assert.Single(bars.FindAll(".loss")).TextContent, StringComparison.Ordinal);
        Assert.Equal(["--fraction: 1", "--fraction: 0.4"], bars.FindAll(".track span").Select(static bar => bar.GetAttribute("style")));
    }

    [Fact]
    public void Journey_LinksStepsAndDrawsTheirConnections()
    {
        var journey = Render<VbJourney>(parameters => parameters
            .Add(item => item.Description, "Paths")
            .Add(item => item.OmittedText, static count => $"{count} left out")
            .Add(item => item.Columns,
            [
                new("Step 1", "3", null, [new("/", "3", 1, "/follow") { IsCurrent = true, Description = "Follow /" }]),
                new("Step 2", "2", "1 ended", [new("/a", "1", 0.5, "/a"), new("Other", "1", 0.5)]),
            ])
            .Add(item => item.Threads, [new(0, 0, 0, 0.5), new(0, 0, 1, 0.25), new(0, 0, 1, 0.01)]));

        Assert.Equal(("true", "Follow /"), (journey.Find("a.entry").GetAttribute("aria-current"), journey.Find("a.entry").GetAttribute("aria-label")));
        Assert.Equal(["18", "9"], journey.FindAll("path[stroke-width]").Select(static path => path.GetAttribute("stroke-width")));
        Assert.Equal("M0,22C20,22,20,74,40,74", journey.FindAll("path[stroke-width]")[1].GetAttribute("d"));
        Assert.Equal("Other", journey.Find("span.other .name").TextContent);
        Assert.Equal("1 left out", journey.Find(".omitted").TextContent);
        Assert.Equal("0", journey.Find("[role=region]").GetAttribute("tabindex"));
    }

    [Fact]
    public void TintTable_IsATableWithEmptyCellsForTheFuture()
    {
        var table = Render<VbTintTable>(parameters => parameters
            .Add(item => item.Caption, "Retention").Add(item => item.NameHeader, "First visit").Add(item => item.TotalHeader, "Visitors")
            .Add(item => item.Columns, ["Day 0", "Day 1"]).Add(item => item.Rows, [new("Mar 10", "4", [new("25%", 0.25, "1 of 4"), null])]));

        Assert.Equal(["First visit", "Visitors", "Day 0", "Day 1"], table.FindAll("thead th").Select(static header => header.TextContent));
        Assert.Equal(["4", "25%", ""], table.FindAll("tbody td").Select(static cell => cell.TextContent));
        Assert.Equal("--fraction: 0.25", table.Find(".tint").GetAttribute("style"));
    }
}
