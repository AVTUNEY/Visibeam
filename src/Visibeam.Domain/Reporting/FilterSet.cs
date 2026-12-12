namespace Visibeam.Domain.Reporting;

public sealed record FilterSet
{
    public static FilterSet None { get; } = new();

    public IReadOnlyList<ReportFilter> Fields { get; init; } = [];

    public IReadOnlyList<PropertyFilter> Properties { get; init; } = [];

    public bool MatchAny { get; init; }

    public bool ExcludeBounces { get; init; }

    public FilterSet? Segment { get; init; }

    public CohortFilter? Cohort { get; init; }

    public bool IsEmpty => Fields.Count == 0 && Properties.Count == 0 && !ExcludeBounces && Segment is null && Cohort is null;

    public static FilterSet Of(params ReportFilter[] fields) => new() { Fields = fields };
}
