using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Visibeam.Client;

internal sealed class ApiConnection(HttpClient http, VisibeamClientOptions options)
{
    private const string Root = "api/v1/";
    private readonly Uri _address = new($"{options.Address.AbsoluteUri.TrimEnd('/')}/{Root}");
    private readonly RetryRules _retries = new(options.MostAttempts, options.LongestWait, options.Clock);

    public async Task<T> SendAsync<T>(
        HttpMethod method, string path, HttpContent? body, IQuery? query, JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        using var answer = await AskAsync(method, path, body, query, isRead: true, cancellationToken).ConfigureAwait(false);
        return await answer.Content.ReadFromJsonAsync(type, cancellationToken).ConfigureAwait(false)
            ?? throw new VisibeamException(answer.StatusCode, "The answer is empty.");
    }

    public async Task SendAsync(HttpMethod method, string path, HttpContent? body, IQuery? query, CancellationToken cancellationToken) =>
        (await AskAsync(method, path, body, query, isRead: false, cancellationToken).ConfigureAwait(false)).Dispose();

    private async Task<HttpResponseMessage> AskAsync(
        HttpMethod method, string path, HttpContent? body, IQuery? query, bool isRead, CancellationToken cancellationToken)
    {
        var text = new QueryText();
        query?.Write(text);
        var content = body is null ? null : await body.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        var answer = await _retries.SendAsync(http, Create, isRepeatable: method == HttpMethod.Get, cancellationToken).ConfigureAwait(false);
        if (answer.IsSuccessStatusCode)
        {
            return answer;
        }

        using (answer)
        {
            throw await FailAsync(answer, cancellationToken).ConfigureAwait(false);
        }

        HttpRequestMessage Create()
        {
            var request = new HttpRequestMessage(method, new Uri(_address, path + text));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Key);
            request.Headers.Accept.ParseAdd(isRead ? "application/json" : "*/*");
            if (content is not null)
            {
                request.Content = new ByteArrayContent(content) { Headers = { ContentType = new("application/json") } };
            }

            return request;
        }
    }

    private static async Task<VisibeamException> FailAsync(HttpResponseMessage answer, CancellationToken cancellationToken)
    {
        try
        {
            var problem = await answer.Content.ReadFromJsonAsync(ApiJsonContext.Default.Problem, cancellationToken).ConfigureAwait(false);
            return new(answer.StatusCode, problem?.Detail ?? answer.StatusCode.ToString(), problem?.Code);
        }
        catch (JsonException)
        {
            return new(answer.StatusCode, $"The server answered {(int)answer.StatusCode}.");
        }
    }
}
