using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal sealed class SessionState(SessionSeed seed)
{
    public Guid Id => seed.Id;

    public Guid SiteId => seed.SiteId;

    public Guid WorkspaceId => seed.WorkspaceId;

    public VisitorDetails Visitor { get; set; } = seed.Visitor;

    public string? DistinctId { get; private set; } = seed.DistinctId;

    public bool IsClaimed { get; private set; }

    public void Restore(string? distinctId, VisitorDetails visitor)
    {
        DistinctId = distinctId;
        Visitor = visitor;
    }

    public bool TryAccept(string? distinctId)
    {
        if (distinctId is null || distinctId == DistinctId)
        {
            return true;
        }

        if (DistinctId is not null)
        {
            return false;
        }

        DistinctId = distinctId;
        IsClaimed = true;
        return true;
    }
}
