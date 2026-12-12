using System.Net.Http.Headers;
using System.Security.Authentication;
using System.Text;
using System.Text.RegularExpressions;

namespace Visibeam.Web.Icons;

internal sealed class IconFetcher(HttpMessageHandler handler) : IDisposable
{
    public const int LargestIcon = 100 * 1024;

    private const int LargestPage = 256 * 1024;
    private const int MostRedirects = 3;
    private const int MostLinks = 3;
    private const string StandardPath = "/favicon.ico";
    private const string Agent = "Mozilla/5.0 (compatible; SiteIcon/1.0)";

    private static readonly TimeSpan _deadline = TimeSpan.FromSeconds(6);

    private readonly HttpMessageInvoker _client = new(handler);

    public void Dispose() => _client.Dispose();

    public async Task<IconImage?> FindAsync(string domain)
    {
        using var deadline = new CancellationTokenSource(_deadline);
        if (!Uri.TryCreate($"https://{domain}/", UriKind.Absolute, out var home) || home.IdnHost != domain)
        {
            return null;
        }

        return await TryImageAsync(new(home, StandardPath), deadline.Token) ?? await FromPageAsync(home, deadline.Token);
    }

    private async Task<IconImage?> FromPageAsync(Uri home, CancellationToken cancellationToken)
    {
        if (await TryGetAsync(home, IsPage, LargestPage, isWhole: false, cancellationToken) is not { } page)
        {
            return null;
        }

        try
        {
            foreach (var link in IconLinks.Find(Encoding.UTF8.GetString(page.Content), page.Address).Take(MostLinks))
            {
                if (await TryImageAsync(link, cancellationToken) is { } image)
                {
                    return image;
                }
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }

        return null;
    }

    private async Task<IconImage?> TryImageAsync(Uri address, CancellationToken cancellationToken) =>
        await TryGetAsync(address, IsImage, LargestIcon, isWhole: true, cancellationToken) is { } found && IconFormat.Recognize(found.Content) is { } type
            ? new(found.Content, type)
            : null;

    private async Task<(byte[] Content, Uri Address)?> TryGetAsync(
        Uri address, Func<MediaTypeHeaderValue?, bool> isWanted, int limit, bool isWhole, CancellationToken cancellationToken)
    {
        try
        {
            for (var step = 0; step <= MostRedirects && IsAllowed(address); step++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, address);
                request.Headers.TryAddWithoutValidation("User-Agent", Agent);
                using var response = await _client.SendAsync(request, cancellationToken);
                if (response.Headers.Location is { } next && (int)response.StatusCode is >= 300 and < 400)
                {
                    address = new(address, next);
                    continue;
                }

                var content = response.IsSuccessStatusCode && isWanted(response.Content.Headers.ContentType)
                    ? await ReadAsync(response.Content, limit, isWhole, cancellationToken)
                    : null;
                return content is null ? null : (content, address);
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or IOException or AuthenticationException or UriFormatException)
        {
            return null;
        }

        return null;
    }

    private static async Task<byte[]?> ReadAsync(HttpContent content, int limit, bool isWhole, CancellationToken cancellationToken)
    {
        if (isWhole && content.Headers.ContentLength > limit)
        {
            return null;
        }

        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[limit + 1];
        var length = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken);
        return isWhole && length > limit ? null : buffer[..length];
    }

    private static bool IsAllowed(Uri address) =>
        address.IsAbsoluteUri && address.Scheme is "https" or "http" && address.IsDefaultPort && address.UserInfo.Length == 0;

    private static bool IsPage(MediaTypeHeaderValue? type) => type?.MediaType is "text/html" or "application/xhtml+xml";

    private static bool IsImage(MediaTypeHeaderValue? type) =>
        type?.MediaType is null or "application/octet-stream"
        || (type.MediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) && !type.MediaType.Contains("svg", StringComparison.OrdinalIgnoreCase));
}
