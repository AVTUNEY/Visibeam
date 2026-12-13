using System.Net.Http;
using Microsoft.AspNetCore.Authentication;

namespace Visibeam.Web.Providers;

internal static partial class ProviderEndpoints
{
    public const string Failed = "ProviderFailed";

    public static void MapProvider(this IEndpointRouteBuilder routes)
    {
        if (routes.ServiceProvider.GetRequiredService<ProviderOptions>().IsConfigured)
        {
            routes.MapGet(Paths.Provider, SendAsync);
        }
    }

    private static async Task SendAsync(HttpContext context, ILogger<ProviderOptions> logger, string? to)
    {
        try
        {
            await context.ChallengeAsync(ProviderOptions.Scheme, new AuthenticationProperties { RedirectUri = Paths.Local(to) });
        }
        catch (Exception exception) when (exception is InvalidOperationException or HttpRequestException or IOException && !context.Response.HasStarted)
        {
            ProviderUnreachable(logger, exception);
            context.Response.Redirect($"{Paths.SignIn}?done={Failed}");
        }
    }

    [LoggerMessage(3064, LogLevel.Warning, "The sign-in provider cannot be reached.")]
    private static partial void ProviderUnreachable(ILogger logger, Exception exception);
}
