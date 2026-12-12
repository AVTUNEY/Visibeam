namespace Visibeam.Conformance.Scenarios;

public sealed class CaseFileTests
{
    private static readonly ConformanceCase[] _cases = [.. CaseLoader.Names().Select(CaseLoader.Load)];

    [Fact]
    public void EveryDeviation_HasARowInTheDocument()
    {
        var document = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "DEVIATIONS.md"));

        var unknown = _cases.SelectMany(static source => source.Deviations.Select(deviation => (source.Name, deviation.Id)))
            .Where(item => !document.Contains($"| {item.Id} |", StringComparison.Ordinal));

        Assert.Empty(unknown);
    }

    [Fact]
    public void EveryCase_PinsValuesWorkedOutByHand() =>
        Assert.Empty(_cases.Where(static source => source.Expected.Count == 0).Select(static source => source.Name));
}
