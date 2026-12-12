using Microsoft.AspNetCore.Components.Authorization;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Accounts;

public sealed class CurrentWorkspace(AuthenticationStateProvider authentication, WorkspaceDirectory workspaces)
{
    public async Task<WorkspaceAccess?> FindAsync(string slug, CancellationToken cancellationToken)
    {
        var state = await authentication.GetAuthenticationStateAsync();
        return state.User.PersonId() is { } personId ? await workspaces.FindAsync(personId, slug, cancellationToken) : null;
    }

    public async Task<IReadOnlyList<WorkspaceAccess>> ListAsync(CancellationToken cancellationToken)
    {
        var state = await authentication.GetAuthenticationStateAsync();
        return state.User.PersonId() is { } personId ? await workspaces.ForPersonAsync(personId, cancellationToken) : [];
    }
}
