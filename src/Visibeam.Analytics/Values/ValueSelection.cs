using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Values;

public sealed record ValueSelection(IReadOnlyList<FilterField> Fields)
{
    public IReadOnlyDictionary<FilterField, IReadOnlyDictionary<string, string>> Names { get; init; } =
        new Dictionary<FilterField, IReadOnlyDictionary<string, string>>();

    public bool KeepsEmpty { get; init; }

    public bool NeedsAnyValue { get; init; }

    public string Search { get; init; } = "";

    public int Offset { get; init; }

    public int? Limit { get; init; }
}
