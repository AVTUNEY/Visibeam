using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Events;

namespace Visibeam.Analytics.Realtime;

public sealed record RecentEvent(Guid Id, Guid SessionId, DateTimeOffset At, EventKind Kind, string? Name, string Path, SessionVisitor Visitor);
