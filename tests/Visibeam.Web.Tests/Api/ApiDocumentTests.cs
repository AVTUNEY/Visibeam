using System.Text.Json.Nodes;
using Visibeam.Testing;
using Visibeam.Web.Api.Document;

namespace Visibeam.Web.Tests.Api;

[Trait("Category", "Docker")]
public sealed class ApiDocumentTests(TestDatabase database)
{
    private const string Rewrite = "VISIBEAM_WRITE_API_DOCUMENT";
    private const int FewestOperations = 120;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string KeptAt => Path.Combine(TestFiles.Root, "docs", "api", "openapi.json");

    [Fact]
    public async Task Document_IsTheOneInTheRepository()
    {
        var served = await ServedAsync();
        if (Environment.GetEnvironmentVariable(Rewrite) is { Length: > 0 })
        {
            await File.WriteAllTextAsync(KeptAt, served, Token);
        }

        var kept = File.Exists(KeptAt) ? await File.ReadAllTextAsync(KeptAt, Token) : "";
        Assert.True(kept == served, "The API and docs/api/openapi.json differ. Run scripts/build-api.sh and look at what changed.");
    }

    [Fact]
    public async Task Document_DescribesEverything()
    {
        var document = JsonNode.Parse(await ServedAsync())!;
        var operations = Operations(document).ToArray();

        Assert.StartsWith("3.1", (string)document["openapi"]!, StringComparison.Ordinal);
        Assert.True(operations.Length >= FewestOperations, $"Only {operations.Length} operations.");
        Assert.Equal(operations.Length, operations.Select(static item => (string)item["operationId"]!).Distinct().Count());
        Assert.Empty(operations.SelectMany(Missing));
        Assert.Empty(document["components"]!["parameters"]!.AsObject().SelectMany(static item => Missing("shared", item.Value!)));
        Assert.Empty(document["tags"]!.AsArray().Where(static tag => tag!["description"] is null).Select(static tag => (string)tag!["name"]!));
        Assert.Empty(document["components"]!["schemas"]!.AsObject().SelectMany(static schema => MissingInSchema(schema.Key, schema.Value!)));
    }

    [Fact]
    public async Task Document_RefersOnlyToWhatItHolds()
    {
        var document = JsonNode.Parse(await ServedAsync())!;

        Assert.DoesNotContain(References(document).Distinct(), reference => Find(document, reference) is null);
    }

    private static IEnumerable<JsonNode> Operations(JsonNode document) =>
        document["paths"]!.AsObject().SelectMany(static path => path.Value!.AsObject()).Select(static method => method.Value!);

    private static IEnumerable<string> Missing(JsonNode operation)
    {
        var id = (string)operation["operationId"]!;
        if (operation["summary"] is null || operation["description"] is null)
        {
            yield return id;
        }

        if (operation["requestBody"] is { } body && body["content"]!["application/json"]!["example"] is null)
        {
            yield return $"{id} body";
        }

        foreach (var missing in (operation["parameters"]?.AsArray() ?? []).Where(static item => item!["$ref"] is null).SelectMany(item => Missing(id, item!)))
        {
            yield return missing;
        }
    }

    private static IEnumerable<string> Missing(string id, JsonNode parameter) =>
        parameter["description"] is null || parameter["example"] is null ? [$"{id} {parameter["name"]}"] : [];

    private static IEnumerable<string> MissingInSchema(string name, JsonNode schema) =>
    [
        .. schema["description"] is null ? [name] : Array.Empty<string>(),
        .. (schema["properties"]?.AsObject() ?? []).Where(static property => property.Value!["description"] is null).Select(property => $"{name}.{property.Key}"),
    ];

    private static IEnumerable<string> References(JsonNode? node) => node switch
    {
        JsonObject values => values.SelectMany(static item => item.Key == "$ref" ? [(string)item.Value!] : References(item.Value)),
        JsonArray items => items.SelectMany(References),
        _ => [],
    };

    private static JsonNode? Find(JsonNode document, string reference) =>
        reference.TrimStart('#', '/').Split('/').Aggregate((JsonNode?)document, static (node, part) => node?[part]);

    private async Task<string> ServedAsync()
    {
        await using var host = new WebHost(database);
        using var visitor = host.CreateVisitor();
        return $"{(await visitor.GetStringAsync(ApiDocument.Address, Token)).TrimEnd()}\n";
    }
}
