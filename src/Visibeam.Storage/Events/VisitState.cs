using Visibeam.Domain.Events;

namespace Visibeam.Storage.Events;

internal sealed class VisitState(Guid id, Guid workspaceId, Guid siteId, Guid sessionId, DateTimeOffset startedAt, DateTimeOffset endedAt)
{
    public static readonly TimeSpan InactivityLimit = TimeSpan.FromMinutes(30);

    public Guid Id => id;

    public Guid WorkspaceId => workspaceId;

    public Guid SiteId => siteId;

    public Guid SessionId => sessionId;

    public DateTimeOffset StartedAt { get; private set; } = startedAt;

    public DateTimeOffset EndedAt { get; private set; } = endedAt;

    public int Views { get; set; }

    public int CustomEvents { get; set; }

    public bool IsWithinReach(DateTimeOffset moment) => moment >= StartedAt - InactivityLimit && moment <= EndedAt + InactivityLimit;

    public void Add(DateTimeOffset moment, EventKind kind)
    {
        StartedAt = moment < StartedAt ? moment : StartedAt;
        EndedAt = moment > EndedAt ? moment : EndedAt;
        if (kind == EventKind.Custom)
        {
            CustomEvents++;
        }
        else
        {
            Views++;
        }
    }
}
