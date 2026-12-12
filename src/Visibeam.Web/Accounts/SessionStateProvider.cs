using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Npgsql;
using Visibeam.Storage.Accounts;

namespace Visibeam.Web.Accounts;

internal sealed class SessionStateProvider(ILoggerFactory logger, SignInService signIn) : RevalidatingServerAuthenticationStateProvider(logger)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromSeconds(15);

    protected override async Task<bool> ValidateAuthenticationStateAsync(AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        try
        {
            return authenticationState.User.SessionId() is { } sessionId && await signIn.IsActiveAsync(sessionId, cancellationToken);
        }
        catch (NpgsqlException)
        {
            return true;
        }
    }
}
