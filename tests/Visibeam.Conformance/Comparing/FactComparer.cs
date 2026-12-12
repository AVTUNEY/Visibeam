namespace Visibeam.Conformance.Comparing;

public static class FactComparer
{
    private const string Missing = "<missing>";

    public static IReadOnlyDictionary<string, string> Compare(
        string referenceName, IReadOnlyDictionary<string, string> reference, string candidateName, IReadOnlyDictionary<string, string> candidate)
    {
        var differences = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in reference.Keys.Union(candidate.Keys))
        {
            var expected = reference.GetValueOrDefault(name, Missing);
            var actual = candidate.GetValueOrDefault(name, Missing);
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                differences[name] = $"{name}\n    {referenceName}: {expected}\n    {candidateName}: {actual}";
            }
        }

        return differences;
    }

    public static IEnumerable<string> Unmet(IReadOnlyDictionary<string, string> expected, IReadOnlyDictionary<string, string> actual) =>
        expected.Where(pair => actual.GetValueOrDefault(pair.Key, Missing) != pair.Value)
            .Select(pair => $"{pair.Key}\n    by hand: {pair.Value}\n    actual: {actual.GetValueOrDefault(pair.Key, Missing)}");
}
