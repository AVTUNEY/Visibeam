using System.Threading.RateLimiting;

namespace Visibeam.Web.Hosting;

internal static class SignInLimits
{
    private const int AttemptsPerWindow = 10;

    private static readonly TimeSpan _window = TimeSpan.FromMinutes(5);

    public static void AddSignInLimits(this IServiceCollection services) => services.AddRateLimiter(static options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(static context =>
            HttpMethods.IsPost(context.Request.Method) && (context.Request.Path == Paths.SignIn || context.Request.Path == Paths.Setup)
                ? RateLimitPartition.GetSlidingWindowLimiter(
                    $"{context.Connection.RemoteIpAddress}",
                    static _ => new() { PermitLimit = AttemptsPerWindow, Window = _window, SegmentsPerWindow = 5 })
                : RateLimitPartition.GetNoLimiter(""));
    });
}
