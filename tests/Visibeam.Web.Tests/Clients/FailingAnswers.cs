using System.Net;
using System.Text;

namespace Visibeam.Web.Tests.Clients;

internal sealed class FailingAnswers(HttpStatusCode status) : HttpMessageHandler
{
    public int Asked { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Asked++;
        return Task.FromResult(new HttpResponseMessage(status) { Headers = { RetryAfter = new(TimeSpan.Zero) }, Content = new StringContent("gone") });
    }
}
