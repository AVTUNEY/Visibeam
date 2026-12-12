using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;

namespace Visibeam.Conformance;

[Trait("Category", "Conformance")]
public sealed class ConformanceTests(ConformanceEnvironment environment)
{
    public static TheoryData<string> Cases() => [.. CaseLoader.Names()];

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Visibeam_ReportsTheSameNumbers(string caseName)
    {
        var source = CaseLoader.Load(caseName);
        var run = environment.Run(source);
        var actual = (await run.Visibeam).Values;
        var differences = FactComparer.Compare("reference", (await run.Reference).Values, "visibeam", actual);
        var declared = source.Deviations.SelectMany(static deviation => deviation.Facts).ToHashSet(StringComparer.Ordinal);

        string[] problems =
        [
            .. differences.Where(pair => !declared.Contains(pair.Key)).Select(static pair => pair.Value),
            .. declared.Where(fact => !differences.ContainsKey(fact)).Select(static fact => $"{fact}\n    is declared as a deviation, but both products agree"),
            .. declared.Where(fact => !source.Expected.ContainsKey(fact)).Select(static fact => $"{fact}\n    is declared as a deviation, but not pinned under expected"),
            .. FactComparer.Unmet(source.Expected, actual),
        ];

        Assert.True(problems.Length == 0, string.Join('\n', problems));
    }
}
