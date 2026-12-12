using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;

namespace Visibeam.Conformance;

[Trait("Category", "HarnessSelfTest")]
public sealed class HarnessSelfTests(ConformanceEnvironment environment)
{
    public static TheoryData<string> Cases() => [.. CaseLoader.Names()];

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task ReferenceAgainstItself_ReportsNoDifferences(string caseName)
    {
        var run = environment.Run(CaseLoader.Load(caseName));

        var differences = FactComparer.Compare("reference", (await run.Reference).Values, "twin", (await run.Twin).Values);

        Assert.True(differences.Count == 0, string.Join('\n', differences.Values));
    }
}
