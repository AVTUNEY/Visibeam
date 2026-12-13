using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Visibeam.Web.Api;

internal static class ApiLimits
{
    public const string Policy = "api-key";
    private const int SecondsPerMinute = 60;
    private const int WaitingPerRequest = 4;

    public static void AddApiLimits(this IServiceCollection services, ApiOptions options) => services.AddRateLimiter(limiter =>
    {
        limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        limiter.OnRejected = static (rejected, _) => RejectAsync(rejected);
        limiter.AddPolicy(Policy, context => RateLimitPartition.Get(
            context.User.FindFirst(KeyAuthentication.KeyClaim)?.Value ?? "", _ => RateLimiter.CreateChained(Requests(options), AtOnce(options))));
    });

    private static TokenBucketRateLimiter Requests(ApiOptions options) => new(new()
    {
        TokenLimit = options.RequestsPerMinute,
        TokensPerPeriod = Math.Max(1, options.RequestsPerMinute / SecondsPerMinute),
        ReplenishmentPeriod = TimeSpan.FromSeconds(Math.Max(1, (double)SecondsPerMinute / options.RequestsPerMinute)),
        QueueLimit = 0,
    });

    private static ConcurrencyLimiter AtOnce(ApiOptions options) => new(new()
    {
        PermitLimit = options.RequestsAtOnce,
        QueueLimit = options.RequestsAtOnce * WaitingPerRequest,
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
    });

    private static async ValueTask RejectAsync(OnRejectedContext rejected)
    {
        var wait = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var known) ? known : TimeSpan.FromSeconds(1);
        var response = rejected.HttpContext.Response;
        response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        response.Headers.CacheControl = "no-store";
        await ApiProblems.TooManyRequests.ExecuteAsync(rejected.HttpContext);
    }
}
