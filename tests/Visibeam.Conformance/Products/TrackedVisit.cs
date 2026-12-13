using System.Net;

namespace Visibeam.Conformance.Products;

internal static class TrackedVisit
{
    public const string Destination = "https://shop.example/sale";

    private static readonly TimeSpan _pause = TimeSpan.FromMilliseconds(1100);
    private static readonly HttpStatusCode[] _answers = [HttpStatusCode.OK, HttpStatusCode.Found, HttpStatusCode.TemporaryRedirect];

    public static async Task OpenAsync(HttpClient visitor, Func<HttpRequestMessage> request, CancellationToken cancellationToken)
    {
        while (true)
        {
            using var message = request();
            using var response = await visitor.SendAsync(message, cancellationToken);
            if (_answers.Contains(response.StatusCode))
            {
                return;
            }

            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                throw new HttpRequestException($"{(int)response.StatusCode} for {message.RequestUri}");
            }

            await Task.Delay(_pause, cancellationToken);
        }
    }
}
