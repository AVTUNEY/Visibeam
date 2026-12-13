using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using Visibeam.Domain.Text;

namespace Visibeam.Web.Api.Tools;

internal static class ToolAnswer
{
    private const int LongestText = 200;
    private const int LongestAnswer = 60_000;
    private const string Cut = "…";
    private static readonly JsonSerializerOptions _plain = new(ApiJson.Options) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Write(object answer, string? site)
    {
        var content = JsonSerializer.SerializeToNode(answer, answer.GetType(), ApiJson.Options);
        var whole = new JsonObject { ["warning"] = ToolTexts.Warning, ["site"] = site, ["answer"] = Shorten(content) };
        var text = whole.ToJsonString(_plain);
        return text.Length <= LongestAnswer ? text : throw new McpException("The answer is too large. Ask for fewer rows or a larger unit.");
    }

    private static JsonNode? Shorten(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject values:
                foreach (var (name, value) in values.ToArray())
                {
                    values[name] = Detached(value);
                }

                return values;
            case JsonArray items:
                for (var position = 0; position < items.Count; position++)
                {
                    items[position] = Detached(items[position]);
                }

                return items;
            default:
                return node;
        }
    }

    private static JsonNode? Detached(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.String && value.GetValue<string>() is { Length: > LongestText } text
            ? $"{SafeText.Clean(text, LongestText)}{Cut}"
            : Shorten(node?.DeepClone());
}
