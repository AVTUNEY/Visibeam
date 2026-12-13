using Visibeam.Analytics.Sessions;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Tools;

internal sealed record ToolRealtime(DateTimeOffset At, long ActiveVisitors, SessionTotals LastHalfHour, IReadOnlyList<RealtimeList> Lists);
