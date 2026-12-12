using Visibeam.Domain.Reporting;

namespace Visibeam.Domain.Behaviour;

public sealed record ReportStep(CohortActionKind Kind, string Value)
{
    private const char Wildcard = '*';
    private const char PathStart = '/';

    public IReadOnlyList<string> Properties { get; init; } = [];

    public bool HasWildcard => Value.Contains(Wildcard, StringComparison.Ordinal);

    public bool CanMatch => Kind == CohortActionKind.Event ? Value.Length > 0 : Value is [PathStart or Wildcard, ..];

    public IReadOnlyList<PropertyFilter> ToConditions() =>
        Kind == CohortActionKind.Event ? [.. Properties.Select(PropertyFilterCode.Parse).OfType<PropertyFilter>()] : [];
}
