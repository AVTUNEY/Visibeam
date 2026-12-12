using Visibeam.Analytics.Sessions;

namespace Visibeam.Web.Features.Sessions;

internal sealed record SessionVisit(Guid Id, IReadOnlyList<SessionEvent> Events);
