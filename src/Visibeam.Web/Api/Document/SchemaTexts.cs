using System.ComponentModel;
using System.Text.Json;
using Microsoft.OpenApi;

namespace Visibeam.Web.Api.Document;

internal static class SchemaTexts
{
    public static void Describe(string name, IOpenApiSchema described)
    {
        if (described is not OpenApiSchema schema)
        {
            return;
        }

        schema.Description = About(name);
        if (schema.Enum is { Count: > 0 } choices)
        {
            schema.Type = JsonSchemaType.String;
            schema.Enum = [.. choices.Where(static choice => choice is not null && choice.GetValueKind() == System.Text.Json.JsonValueKind.String)];
        }

        foreach (var (property, value) in schema.Properties ?? new Dictionary<string, IOpenApiSchema>())
        {
            Describe(name, property, value);
        }
    }

    public static string? About(string name) => ApiTexts.Find($"type.{name}")
        ?? (SchemaNames.Suffixes.FirstOrDefault(suffix => name.EndsWith(suffix, StringComparison.Ordinal)) is { } ending ? ApiTexts.Find($"suffix.{ending}") : null);

    private static void Describe(string schema, string property, IOpenApiSchema value)
    {
        string[] keys = [$"prop.{schema}.{property}", $"prop.{property}"];
        var key = keys.FirstOrDefault(static key => ApiTexts.Find(key) is not null);
        if (key is null)
        {
            return;
        }

        value.Description = ApiTexts.Find(key);
        if (value is OpenApiSchema plain && ApiTexts.Example(key) is { } example)
        {
            plain.Examples = [ExampleValues.Read(example, plain)];
        }
    }
}
