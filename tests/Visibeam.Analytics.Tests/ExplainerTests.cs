using Visibeam.Analytics.Explaining;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Tests;

public sealed class ExplainerTests
{
    [Fact]
    public void OneGrowingChannel_ExplainsEverything()
    {
        var explanation = Explain(Visitors("", 1400, 1000), (FilterField.Channel, [Visitors("Email", 400, 0), Visitors("Search", 500, 500), Visitors("Direct", 500, 500)]));

        Assert.True(explanation.HasMoved);
        Assert.Equal(3 * Math.Sqrt(2400), explanation.NormalVariation);
        Assert.Equal(new Cause(FilterField.Channel, "Email", 400, 0, 1), Assert.Single(explanation.Causes));
    }

    [Fact]
    public void ValuesThatMoveLikeTheRest_ExplainNothing()
    {
        var explanation = Explain(Visitors("", 1400, 1000), (FilterField.Country, [Visitors("GE", 700, 500), Visitors("US", 700, 500)]), (FilterField.Browser, [Visitors("Chrome", 1400, 1000)]));

        Assert.True(explanation.HasMoved);
        Assert.Empty(explanation.Causes);
    }

    [Fact]
    public void LargeValue_StandsOutAgainstAQuietRest()
    {
        var explanation = Explain(Visitors("", 1400, 1000), (FilterField.Device, [Visitors("mobile", 1200, 800), Visitors("desktop", 200, 200)]));

        Assert.Equal("mobile", Assert.Single(explanation.Causes).Value);
    }

    [Fact]
    public void OppositeMovements_AreShownWithoutAShareWhenTheTotalIsSteady()
    {
        var explanation = Explain(Visitors("", 1000, 1000), (FilterField.Channel, [Visitors("Email", 300, 100), Visitors("Search", 700, 900)]));

        Assert.False(explanation.HasMoved);
        Assert.Equal([("Email", 200L, null), ("Search", -200L, null)], explanation.Causes.Select(static cause => (cause.Value, cause.Difference, cause.Share)));
    }

    [Fact]
    public void ChanceMovements_AreLeftOut()
    {
        Assert.Empty(Explain(Visitors("", 108, 100), (FilterField.Channel, [Visitors("Email", 8, 0), Visitors("Direct", 100, 100)])).Causes);
        Assert.Single(Explain(Visitors("", 109, 100), (FilterField.Channel, [Visitors("Email", 9, 0), Visitors("Direct", 100, 100)])).Causes);
        Assert.Empty(Explain(Visitors("", 10_100, 10_000), (FilterField.Channel, [Visitors("Email", 100, 0), Visitors("Direct", 10_000, 10_000)])).Causes);
    }

    [Fact]
    public void ViewsOfOneBusyVisitor_AreNotAMovement()
    {
        var explanation = Explainer.Explain(
            HeadlineMetric.Views,
            new("", new(101, 160, 3700), new(100, 100, 100)),
            [(FilterField.Path, [new("/x", new(1, 60, 3600), default)])]);

        Assert.Equal(60, explanation.Difference);
        Assert.Equal(3 * Math.Sqrt(3800), explanation.NormalVariation);
        Assert.False(explanation.HasMoved);
        Assert.Empty(explanation.Causes);
    }

    [Fact]
    public void List_HasTwoValuesPerFieldAndTheLargestFirst()
    {
        var explanation = Explain(
            Visitors("", 2000, 1000),
            (FilterField.Path, [Visitors("/a", 300, 0), Visitors("/b", 500, 0), Visitors("/c", 400, 0)]),
            (FilterField.Channel, [Visitors("Email", 450, 0)]));

        Assert.Equal(["/b", "Email", "/c"], explanation.Causes.Select(static cause => cause.Value));
        Assert.Equal([0.5, 0.45, 0.4], explanation.Causes.Select(static cause => cause.Share!.Value));
    }

    [Fact]
    public void NothingBefore_HasNoExplanation() => Assert.Empty(Explain(Visitors("", 50, 0), (FilterField.Channel, [Visitors("Email", 50, 0)])).Causes);

    private static Movement Visitors(string value, long now, long before) => new(value, new(now, now, now), new(before, before, before));

    private static Explanation Explain(Movement total, params (FilterField Field, IReadOnlyList<Movement> Values)[] fields) =>
        Explainer.Explain(HeadlineMetric.Visitors, total, fields);
}
