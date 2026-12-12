using Visibeam.Analytics.Lists;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Comparing;

public sealed class ApiRules
{
    public Dictionary<ListKind, string> Lists { get; set; } = [];

    public Dictionary<FilterField, string> Filters { get; set; } = [];

    public Dictionary<FilterOperator, string> Operators { get; set; } = [];

    public Dictionary<ComparisonKind, string> Comparisons { get; set; } = [];

    public BucketFormats Buckets { get; set; } = new();

    public static ApiRules Load() => YamlFile.Load<ApiRules>("rules", "api.yml");
}
