using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Events;

namespace Visibeam.Web.Api.Contracts;

internal sealed record RealtimeEvent(Guid Id, Guid SessionId, DateTimeOffset At, EventKind Kind, string? Name, string Path, SessionVisitor Visitor);
