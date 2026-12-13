using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace Visibeam.Web.Api.Document;

internal static class ExampleValues
{
    public static JsonNode Read(string example, IOpenApiSchema? schema)
    {
        var type = schema?.Type ?? JsonSchemaType.String;
        return (type & (JsonSchemaType.Integer | JsonSchemaType.Number | JsonSchemaType.Boolean | JsonSchemaType.Array | JsonSchemaType.Object)) != default
            ? JsonNode.Parse(example)!
            : JsonValue.Create(example);
    }
}
