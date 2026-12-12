using Visibeam.Ingestion.Identity;

namespace Visibeam.Storage.Events;

internal static class SessionResolver
{
    public static async Task ResolveAsync(WriteScope scope, IReadOnlyList<PlacedEvent> events)
    {
        var sessions = await SessionTable.LockAsync(scope, Seeds(events, static placed => placed.Event.SessionKey, carriesIdentity: false));
        var refused = new List<PlacedEvent>();
        foreach (var placed in events)
        {
            placed.Session = sessions[(placed.Event.SiteId, placed.Event.SessionKey)];
            if (!placed.Session.TryAccept(placed.Event.DistinctId))
            {
                refused.Add(placed);
            }
        }

        await SessionTable.SaveClaimsAsync(scope, sessions.Values);
        if (refused.Count > 0)
        {
            var separate = await SessionTable.LockAsync(scope, Seeds(refused, DerivedId, carriesIdentity: true));
            foreach (var placed in refused)
            {
                placed.Session = separate[(placed.Event.SiteId, DerivedId(placed))];
            }
        }
    }

    private static Guid DerivedId(PlacedEvent placed) =>
        SessionIdentity.DerivedSessionId(placed.Event.SessionKey, placed.Event.DistinctId!);

    private static SessionSeed[] Seeds(IEnumerable<PlacedEvent> events, Func<PlacedEvent, Guid> id, bool carriesIdentity) =>
    [
        .. events.GroupBy(placed => (placed.Event.SiteId, Id: id(placed))).Select(group =>
        {
            var first = group.First().Event;
            return new SessionSeed(
                group.Key.Id,
                first.WorkspaceId,
                group.Key.SiteId,
                carriesIdentity ? first.DistinctId : null,
                first.Visitor,
                first.OccurredAt,
                group.Last().Event.OccurredAt);
        }),
    ];
}
