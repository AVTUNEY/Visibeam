namespace Visibeam.Conformance.Comparing;

public sealed class FactComparerTests
{
    [Fact]
    public void Compare_ReportsChangedAndMissingFacts()
    {
        var reference = new Dictionary<string, string> { ["same"] = "1", ["changed"] = "1", ["only-reference"] = "1" };
        var ours = new Dictionary<string, string> { ["same"] = "1", ["changed"] = "2", ["only-ours"] = "0" };

        var differences = FactComparer.Compare("reference", reference, "visibeam", ours);

        Assert.Equal(["changed", "only-ours", "only-reference"], differences.Keys);
        Assert.Contains("reference: 1", differences["changed"], StringComparison.Ordinal);
        Assert.Contains("visibeam: 2", differences["changed"], StringComparison.Ordinal);
    }

    [Fact]
    public void Unmet_ReportsWhatDiffersFromTheHandMadeValue() =>
        Assert.Equal(2, FactComparer.Unmet(
            new Dictionary<string, string> { ["a"] = "1", ["b"] = "1", ["c"] = "1" },
            new Dictionary<string, string> { ["a"] = "1", ["b"] = "2" }).Count());
}
