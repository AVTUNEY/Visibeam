using Visibeam.Analytics.Sessions;

namespace Visibeam.Web.Features.Sessions;

public sealed record SessionVisit(Guid Id, IReadOnlyList<SessionEvent> Events);
