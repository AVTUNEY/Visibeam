using System.Reflection;
using System.Text.Json.Nodes;

namespace Visibeam.Web.Api.Document;

internal static class ApiExamples
{
    private const string Resource = "api-examples.json";

    public static JsonObject Bodies { get; } = Load();

    private static JsonObject Load()
    {
        using var stream = typeof(ApiExamples).Assembly.GetManifestResourceStream(Resource)!;
        return JsonNode.Parse(stream)!.AsObject();
    }
}
