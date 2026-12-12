using Visibeam.Analytics.Sessions;
using Visibeam.Components.Formatting;

namespace Visibeam.Web.Features.Sessions;

internal sealed record SessionDay(DateOnly Date, IReadOnlyList<SessionVisit> Visits)
{
    public static IReadOnlyList<SessionDay> Group(IReadOnlyList<SessionEvent> events, ReportFormat format) =>
    [
        .. events.GroupBy(item => format.LocalDate(item.At)).Select(static day => new SessionDay(
            day.Key, [.. day.GroupBy(static item => item.VisitId).Select(static visit => new SessionVisit(visit.Key, [.. visit]))])),
    ];
}
