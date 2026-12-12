using Visibeam.Domain.Reporting;

namespace Visibeam.Domain.Audiences;

public sealed record AudienceDefinition
{
    public IReadOnlyList<string> Fields { get; init; } = [];

    public IReadOnlyList<string> Properties { get; init; } = [];

    public bool MatchAny { get; init; }

    public CohortAction? Action { get; init; }

    public string? Range { get; init; }

    public static AudienceDefinition From(FilterSet filters, CohortAction? action = null, RangeSelection? range = null) => new()
    {
        Fields = [.. filters.Fields.Select(FilterCode.Format)],
        Properties = [.. filters.Properties.Select(PropertyFilterCode.Format)],
        MatchAny = filters.MatchAny,
        Action = action,
        Range = range?.Code,
    };

    public FilterSet ToFilters() => new()
    {
        Fields = [.. Fields.Select(FilterCode.Parse).OfType<ReportFilter>()],
        Properties = [.. Properties.Select(PropertyFilterCode.Parse).OfType<PropertyFilter>()],
        MatchAny = MatchAny,
    };
}
