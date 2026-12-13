using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Signals;

public sealed class SignalMembers(TenantSessions sessions)
{
    public async Task<IReadOnlyList<SignalMember>> ListAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return [];
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await OfAsync(session, null, cancellationToken);
    }

    public async Task<string> ZoneAsync(WorkspaceAccess access, TimeZoneInfo fallback, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return (await ZoneAsync(session, fallback, cancellationToken)).Id;
    }

    public static async Task<IReadOnlyList<SignalMember>> OfAsync(TenantSession session, Guid[]? chosen, CancellationToken cancellationToken)
    {
        var members = session.Configuration.Memberships.Where(member => member.WorkspaceId == session.Access.WorkspaceId && (chosen == null || chosen.Contains(member.PersonId)));
        return await members
            .Join(session.Configuration.People, static member => member.PersonId, static person => person.Id, static (_, person) => person)
            .Where(static person => person.DisabledAt == null)
            .OrderBy(static person => person.DisplayName).ThenBy(static person => person.Id)
            .Select(static person => new SignalMember(person.Id, person.DisplayName, person.Email, person.Culture))
            .ToListAsync(cancellationToken);
    }

    internal static async Task<Guid[]> KeepMembersAsync(TenantSession session, IReadOnlyCollection<Guid> chosen, CancellationToken cancellationToken) =>
        [.. (await OfAsync(session, [.. chosen], cancellationToken)).Select(static member => member.PersonId)];

    internal static async Task<TimeZoneInfo> ZoneAsync(TenantSession session, TimeZoneInfo fallback, CancellationToken cancellationToken)
    {
        var name = await session.Configuration.Memberships
            .Where(static member => member.Role == WorkspaceRole.Owner)
            .OrderBy(static member => member.CreatedAt).ThenBy(static member => member.PersonId)
            .Join(session.Configuration.People, static member => member.PersonId, static person => person.Id, static (_, person) => person.TimeZone)
            .FirstOrDefaultAsync(cancellationToken);
        return TimeZoneNames.Find(name) ?? fallback;
    }
}
