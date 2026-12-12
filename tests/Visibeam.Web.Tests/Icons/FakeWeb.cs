using System.Net;
using System.Net.Http.Headers;

namespace Visibeam.Web.Tests.Icons;

internal sealed class FakeWeb : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpResponseMessage>> _pages = [];

    public List<string> Requests { get; } = [];

    public FakeWeb Page(string address, string? type, byte[] content)
    {
        _pages[address] = () =>
        {
            var body = new ByteArrayContent(content);
            body.Headers.ContentType = type is null ? null : MediaTypeHeaderValue.Parse(type);
            return new(HttpStatusCode.OK) { Content = body };
        };
        return this;
    }

    public FakeWeb Redirect(string address, string target)
    {
        _pages[address] = () => new(HttpStatusCode.Found) { Headers = { Location = new(target, UriKind.RelativeOrAbsolute) } };
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var address = request.RequestUri!.AbsoluteUri;
        lock (Requests)
        {
            Requests.Add(address);
        }

        return Task.FromResult(_pages.TryGetValue(address, out var page) ? page() : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
