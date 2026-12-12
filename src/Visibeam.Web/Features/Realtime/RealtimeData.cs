using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Realtime;
using Visibeam.Analytics.Series;
using Visibeam.Analytics.Sessions;

namespace Visibeam.Web.Features.Realtime;

public sealed record RealtimeData
{
    public DateTimeOffset At { get; init; }

    public SessionTotals? Active { get; init; }

    public SessionTotals? Totals { get; init; }

    public IReadOnlyList<SeriesPoint>? Series { get; init; }

    public Dictionary<ListKind, IReadOnlyList<ListRow>?> Lists { get; init; } = [];

    public IReadOnlyList<RecentEvent>? Feed { get; init; }
}
