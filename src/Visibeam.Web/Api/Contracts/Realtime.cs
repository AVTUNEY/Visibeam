using Visibeam.Analytics.Sessions;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Realtime(
    DateTimeOffset At, long ActiveVisitors, SessionTotals LastHalfHour, IReadOnlyList<TrafficPoint> Minutes, IReadOnlyList<RealtimeList> Lists, IReadOnlyList<RealtimeEvent> Latest);
