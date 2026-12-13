using Visibeam.Analytics.Lists;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Comparing;

public sealed class NameRules
{
    private static readonly NameMap _unchanged = new(new Dictionary<string, string>());

    private readonly Dictionary<string, NameMap> _maps = YamlFile.Load<Dictionary<string, Dictionary<string, string>>>("rules", "names.yml")
        .ToDictionary(static pair => pair.Key, static pair => new NameMap(pair.Value), StringComparer.OrdinalIgnoreCase);

    public NameMap AdPlatforms => _maps[nameof(AdPlatforms)];

    public NameMap For(ListKind kind) => _maps.GetValueOrDefault($"{kind}", _unchanged);

    public NameMap For(FilterField field) => _maps.GetValueOrDefault($"{field}s", _unchanged);
}
