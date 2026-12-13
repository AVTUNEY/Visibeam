using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Auditing;

internal static class AuditWriter
{
    private const int LongestText = 300;

    public static void Record(this TenantSession session, DateTimeOffset now, AuditFact fact) =>
        session.Record(now, new(session.Access.PersonId, session.Access.PersonName), fact);

    public static void Record(this TenantSession session, DateTimeOffset now, AuditActor actor, AuditFact fact) =>
        session.Configuration.Add(Entry(session.Access.WorkspaceId, now, actor, fact));

    public static void Record(this DatabaseSession session, DateTimeOffset now, AuditActor actor, AuditFact fact) =>
        session.Context.Add(Entry(null, now, actor, fact));

    public static AuditEntry Entry(Guid? workspaceId, DateTimeOffset now, AuditActor actor, AuditFact fact) => new()
    {
        Id = Guid.CreateVersion7(now),
        WorkspaceId = workspaceId,
        OccurredAt = now,
        Action = fact.Action,
        PersonId = actor.PersonId,
        PersonName = actor.Name,
        Subject = Shorten(fact.Subject),
        Earlier = Shorten(fact.Earlier),
        Later = Shorten(fact.Later),
    };

    private static string? Shorten(string? text) => text is { Length: > LongestText } ? text[..LongestText] : text;
}
