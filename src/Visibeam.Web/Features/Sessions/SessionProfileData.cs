using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Events;

namespace Visibeam.Web.Features.Sessions;

public sealed record SessionProfileData
{
    public bool IsMissing { get; init; }

    public SessionProfile? Profile { get; init; }

    public IReadOnlyList<SessionEvent>? Events { get; init; }

    public int Page { get; init; } = 1;

    public bool HasOlder { get; init; }

    public IReadOnlyList<EventProperty>? Properties { get; init; }

    public LinkedSessions? Linked { get; init; }
}
