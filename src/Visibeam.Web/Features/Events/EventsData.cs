using Visibeam.Analytics.Events;
using Visibeam.Web.Features.Properties;

namespace Visibeam.Web.Features.Events;

public sealed record EventsData
{
    public EventTotals? Totals { get; init; }

    public EventTotals? TotalsBefore { get; init; }

    public IReadOnlyList<EventSeriesPoint>? Series { get; init; }

    public IReadOnlyList<EventSeriesPoint>? SeriesBefore { get; init; }

    public IReadOnlyList<EventName>? Names { get; init; }

    public PropertyData? Properties { get; init; }

    public EventLog? Log { get; init; }
}
