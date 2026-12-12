namespace Visibeam.Storage.Events;

internal sealed class VisitAssigner
{
    private readonly Dictionary<(Guid SiteId, Guid SessionId), List<VisitState>> _visits = [];

    private readonly HashSet<VisitState> _touched = [];

    public IReadOnlyCollection<VisitState> Touched => _touched;

    public void Load(VisitState visit) => For(visit.SiteId, visit.SessionId).Add(visit);

    public void Assign(PlacedEvent placed)
    {
        var moment = placed.Event.OccurredAt;
        var session = placed.Session;
        var candidates = For(session.SiteId, session.Id);
        var visit = FindEarliest(candidates, moment);
        if (visit is null)
        {
            visit = new(Guid.CreateVersion7(moment), session.WorkspaceId, session.SiteId, session.Id, moment, moment);
            candidates.Add(visit);
        }

        visit.Add(moment, placed.Event.Kind);
        _touched.Add(visit);
        placed.Visit = visit;
    }

    private static VisitState? FindEarliest(List<VisitState> candidates, DateTimeOffset moment)
    {
        VisitState? earliest = null;
        foreach (var candidate in candidates)
        {
            if (candidate.IsWithinReach(moment) && (earliest is null || candidate.StartedAt < earliest.StartedAt))
            {
                earliest = candidate;
            }
        }

        return earliest;
    }

    private List<VisitState> For(Guid siteId, Guid sessionId)
    {
        if (!_visits.TryGetValue((siteId, sessionId), out var visits))
        {
            _visits[(siteId, sessionId)] = visits = [];
        }

        return visits;
    }
}
