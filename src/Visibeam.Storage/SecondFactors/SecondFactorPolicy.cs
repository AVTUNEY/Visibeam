using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.SecondFactors;

internal static class SecondFactorPolicy
{
    public static async Task<bool> IsRequiredAsync(DatabaseSession session, Person person, CancellationToken cancellationToken)
    {
        if (person.RequiresSecondFactor
            || await session.Context.Installations.AnyAsync(static installation => installation.RequiresSecondFactor, cancellationToken))
        {
            return true;
        }

        await session.SetScopeAsync(DatabaseScopes.Person, person.Id, cancellationToken);
        return await session.Context.Memberships.Where(membership => membership.PersonId == person.Id)
            .Join(session.Context.Workspaces, static membership => membership.WorkspaceId, static workspace => workspace.Id, static (_, workspace) => workspace)
            .AnyAsync(static workspace => workspace.RequiresSecondFactor, cancellationToken);
    }

    public static Task<bool> IsOnAsync(DatabaseSession session, Guid personId, CancellationToken cancellationToken) =>
        session.Context.SecondFactors.AnyAsync(factor => factor.PersonId == personId && factor.ConfirmedAt != null, cancellationToken);
}
