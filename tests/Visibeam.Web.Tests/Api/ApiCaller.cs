using System.Text;
using System.Text.Json.Nodes;

namespace Visibeam.Web.Tests.Api;

internal sealed class ApiCaller(WebHost host, JsonNode document, string? key)
{
    private const string Json = "application/json";

    private static readonly Dictionary<string, string> _needed = new(StringComparer.Ordinal)
    {
        ["getAttribution"] = "goal=event&is=purchase",
        ["getEventPropertyValues"] = "property=text.plan",
        ["getEventPropertySeries"] = "property=text.plan",
        ["getSessionPropertyValues"] = "property=text.tier",
        ["getSessionPropertySeries"] = "property=text.tier",
        ["getClickHeatmap"] = "path=/recorded",
        ["getScrollHeatmap"] = "path=/recorded",
        ["deleteSite"] = "name=Shop",
    };

    public IEnumerable<(string Method, string Path, JsonNode Operation)> Operations => document["paths"]!.AsObject()
        .SelectMany(static path => path.Value!.AsObject().Select(method => (method.Key, path.Key, method.Value!)));

    public async Task<ApiAnswer> SendAsync(string operation, IReadOnlyDictionary<string, Guid> ids, Action<JsonNode>? change = null, string? query = null)
    {
        var (method, path, described) = Operations.Single(item => (string)item.Operation["operationId"]! == operation);
        query ??= _needed.GetValueOrDefault(operation);
        using var request = new HttpRequestMessage(new(method.ToUpperInvariant()), $"{Fill(path, ids)}{(query is null ? "" : $"?{query}")}");
        if (described["requestBody"]?["content"]?[Json]?["example"]?.DeepClone() is { } body)
        {
            PointTo(body, ids);
            change?.Invoke(body);
            request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, Json);
        }

        if (key is not null)
        {
            request.Headers.Add("Authorization", $"Bearer {key}");
        }

        using var visitor = host.CreateVisitor();
        using var answer = await visitor.SendAsync(request, TestContext.Current.CancellationToken);
        return new(operation, answer.StatusCode, await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), answer.Content.Headers.ContentType?.MediaType);
    }

    private static string Fill(string path, IReadOnlyDictionary<string, Guid> ids) => string.Join('/', path.Split('/').Select(part =>
        !part.StartsWith('{') ? part : part == "{kind}" ? "pages" : ids[part.Trim('{', '}')].ToString()));

    private static void PointTo(JsonNode body, IReadOnlyDictionary<string, Guid> ids)
    {
        foreach (var part in (body as JsonObject)?["parts"]?.AsArray() ?? [])
        {
            if (part!["siteId"] is not null)
            {
                part["siteId"] = ids["siteId"].ToString();
            }
        }
    }
}
