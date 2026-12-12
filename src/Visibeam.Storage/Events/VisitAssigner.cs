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
        var visit = Find(candidates, moment);
        if (visit is null)
        {
            visit = new(Guid.CreateVersion7(moment), session.WorkspaceId, session.SiteId, session.Id, moment, moment);
            candidates.Add(visit);
            _touched.Add(visit);
        }

        if (placed.IsActivity)
        {
            visit.Add(moment, placed.Event.Kind);
            _touched.Add(visit);
        }

        placed.Visit = visit;
    }

    private static VisitState? Find(List<VisitState> candidates, DateTimeOffset moment)
    {
        var reachable = candidates.Where(candidate => candidate.IsWithinReach(moment)).ToArray();
        return reachable.Where(candidate => candidate.StartedAt <= moment).MaxBy(static candidate => candidate.StartedAt)
            ?? reachable.MinBy(static candidate => candidate.StartedAt);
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
