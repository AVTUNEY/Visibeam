using Visibeam.Domain.Plans;

namespace Visibeam.Domain.Tests.Plans;

public sealed class PlanCatalogueTests
{
    [Fact]
    public void WithoutConfiguration_OnePlanHasNoLimits()
    {
        var catalogue = new PlanCatalogue(new());

        var plan = Assert.Single(catalogue.Offered);
        Assert.Same(plan, catalogue.Standard);
        Assert.False(catalogue.HasChoice);
        Assert.Equal(Plan.Unlimited, plan.Code);
        Assert.Equal((null, null, null, null), (plan.MonthlyEvents, plan.Sites, plan.Members, plan.KeptDays));
        Assert.True(plan.AllowsSites(10_000) && plan.AllowsMembers(10_000));
        Assert.All(Enum.GetValues<PlanFeature>(), feature => Assert.Contains(feature, plan.Features));
    }

    [Fact]
    public void Plans_AreOrderedBySizeAndNamedInTheLanguage()
    {
        var catalogue = new PlanCatalogue(new()
        {
            Standard = "free",
            Offered = new()
            {
                ["business"] = new(),
                ["free"] = new() { MonthlyEvents = 100, Sites = 1, Names = new() { ["en"] = "Free", ["ka"] = "უფასო" }, Price = "0" },
            },
        });

        Assert.Equal(["free", "business"], catalogue.Offered.Select(static plan => plan.Code));
        Assert.Equal(("უფასო", "Free", null), (catalogue.Name("free", "ka"), catalogue.Name("free", "fr"), catalogue.Name("business", "en")));
        Assert.True(catalogue.Standard.AllowsSites(0));
        Assert.False(catalogue.Standard.AllowsSites(1));
    }

    [Fact]
    public void Mistakes_AreRefusedAtTheStart()
    {
        Assert.Throws<InvalidOperationException>(static () => new PlanCatalogue(new() { Standard = "missing" }));
        Assert.Throws<InvalidOperationException>(static () => new PlanCatalogue(new() { Offered = new() { ["paid"] = new() } }));
        foreach (var options in new PlanOptions[] { new() { MonthlyEvents = 0 }, new() { Sites = -1 }, new() { Members = 0 }, new() { KeptDays = 29 }, new() { GraceEvents = -1 } })
        {
            Assert.Throws<InvalidOperationException>(() => new PlanCatalogue(new() { Standard = "paid", Offered = new() { ["paid"] = options } }));
        }
    }
}
