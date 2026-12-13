using System.Net;

namespace Visibeam.Client;

internal sealed class RetryRules(int mostAttempts, TimeSpan longestWait, TimeProvider clock)
{
    private const double JitterShare = 0.5;
    private static readonly TimeSpan _firstWait = TimeSpan.FromMilliseconds(500);

    public async Task<HttpResponseMessage> SendAsync(
        HttpClient http, Func<HttpRequestMessage> create, bool isRepeatable, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            TimeSpan wait;
            try
            {
                using var request = create();
                var answer = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
                var asked = WaitOf(answer);
                wait = asked ?? Backoff(attempt);
                if (attempt >= mostAttempts || !MayRepeat(answer.StatusCode, isRepeatable) || wait > longestWait)
                {
                    return answer;
                }

                answer.Dispose();
            }
            catch (HttpRequestException) when (isRepeatable && attempt < mostAttempts)
            {
                wait = Backoff(attempt);
            }

            await Task.Delay(wait, clock, cancellationToken).ConfigureAwait(false);
        }
    }

    private static bool MayRepeat(HttpStatusCode status, bool isRepeatable) =>
        status == HttpStatusCode.TooManyRequests
        || (isRepeatable && status is HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout);

    private static TimeSpan Backoff(int attempt) =>
        _firstWait * Math.Pow(2, attempt - 1) * (1 + (JitterShare * Random.Shared.NextDouble()));

    private TimeSpan? WaitOf(HttpResponseMessage answer) =>
        answer.Headers.RetryAfter is not { } retry ? null : retry.Delta ?? (retry.Date is { } date && date > clock.GetUtcNow() ? date - clock.GetUtcNow() : TimeSpan.Zero);
}
