namespace Visibeam.Conformance.Comparing;

public sealed class NameMap(IReadOnlyDictionary<string, string> names)
{
    private readonly Dictionary<string, string> _toReference =
        names.ToDictionary(static pair => pair.Value, static pair => pair.Key, StringComparer.Ordinal);

    public string ToOurs(string value) => names.GetValueOrDefault(value, value);

    public string ToReference(string value) => _toReference.GetValueOrDefault(value, value);
}
