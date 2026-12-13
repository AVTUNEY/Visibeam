using System.Net;
using System.Text.RegularExpressions;

namespace Visibeam.Web.Tests.Accounts;

internal sealed partial class Browser(WebHost host)
{
    private readonly Dictionary<string, string> _cookies = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, string> Cookies => _cookies;

    public Uri Address { get; private set; } = new("http://localhost/");

    public string Page { get; private set; } = "";

    public HttpStatusCode Status { get; private set; }

    public Task OpenAsync(string path) => SendAsync(HttpMethod.Get, new(Address, path), null);

    public Task SubmitAsync(string handler, params (string Name, string Value)[] fields) => SendAsync(
        HttpMethod.Post,
        Address,
        [
            new("_handler", handler),
            new(TestForms.TokenField, WebUtility.HtmlDecode(VerificationToken().Match(Page).Groups[1].Value)),
            .. fields.Select(static field => KeyValuePair.Create(field.Name, field.Value)),
        ]);

    public void OpenForm(string path) => Address = new(Address, path);

    public void Forget(string cookie) => _cookies.Remove(cookie);

    public async Task<HttpResponseMessage> SendOnceAsync(HttpMethod method, Uri address, KeyValuePair<string, string>[]? fields)
    {
        using var request = new HttpRequestMessage(method, address) { Content = fields is null ? null : new FormUrlEncodedContent(fields) };
        request.Headers.TryAddWithoutValidation("Cookie", string.Join("; ", _cookies.Select(static cookie => $"{cookie.Key}={cookie.Value}")));
        var response = await host.CreateVisitor().SendAsync(request, CancellationToken.None);
        foreach (var header in response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [])
        {
            var parts = header.Split(';')[0].Split('=', 2);
            _cookies.Remove(parts[0]);
            if (parts[1].Length > 0)
            {
                _cookies[parts[0]] = parts[1];
            }
        }

        return response;
    }

    private async Task SendAsync(HttpMethod method, Uri address, KeyValuePair<string, string>[]? fields)
    {
        Address = address;
        using var response = await SendOnceAsync(method, address, fields);
        if (response.Headers.Location is { } location)
        {
            var next = new Uri(address, location);
            if (next.Host == address.Host)
            {
                await SendAsync(HttpMethod.Get, next, null);
                return;
            }

            Address = next;
        }

        Status = response.StatusCode;
        Page = await response.Content.ReadAsStringAsync(CancellationToken.None);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex VerificationToken();
}
