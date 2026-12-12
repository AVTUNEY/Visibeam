using Visibeam.Analytics.Values;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Changes;

public sealed record ChangeRequest(ValueSelection Values)
{
    public HeadlineMetric Metric { get; init; }

    public ChangeColumn Column { get; init; }

    public bool IsAscending { get; init; }
}
