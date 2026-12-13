using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Document;

internal sealed class OperationTexts : IOpenApiOperationTransformer
{
    private static readonly (string Status, string Name)[] _problems =
        [("400", "Invalid"), ("401", "NoKey"), ("403", "Forbidden"), ("404", "NotFound"), ("429", "TooManyRequests"), ("503", "Unavailable")];

    private static readonly string[] _shared =
    [
        .. typeof(ReportQuery).GetProperties().Select(static property => property.GetCustomAttribute<FromQueryAttribute>()!.Name!),
        ApiPlaces.SiteId, ApiPlaces.WorkspaceId, "unit", "page", "limit", "order",
    ];

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var id = operation.OperationId!;
        operation.Summary = ApiTexts.Find($"op.{id}");
        operation.Description = ApiTexts.Example($"op.{id}");
        operation.Parameters ??= [];
        AddPathParameters(operation, context.Description.RelativePath!);
        foreach (var parameter in operation.Parameters.OfType<OpenApiParameter>())
        {
            Describe(parameter, id, context.Description.ParameterDescriptions.FirstOrDefault(item => item.Name == parameter.Name)?.ParameterDescriptor?.ParameterType);
        }

        Share(operation.Parameters, context.Document!);
        if (operation.RequestBody?.Content is { } content && ApiExamples.Bodies[id] is { } example)
        {
            foreach (var media in content.Values)
            {
                media.Example = example.DeepClone();
            }
        }

        operation.Responses ??= [];
        foreach (var (status, name) in _problems)
        {
            operation.Responses[status] = new OpenApiResponseReference(name, context.Document);
        }

        if (context.Description.HttpMethod != HttpMethods.Get)
        {
            operation.Responses["409"] = new OpenApiResponseReference("Conflict", context.Document);
        }

        return Task.CompletedTask;
    }

    private static void Share(IList<IOpenApiParameter> parameters, OpenApiDocument document)
    {
        for (var position = 0; position < parameters.Count; position++)
        {
            if (parameters[position].Name is { } name && _shared.Contains(name))
            {
                document.AddComponent(name, parameters[position]);
                parameters[position] = new OpenApiParameterReference(name, document);
            }
        }
    }

    private static void AddPathParameters(OpenApiOperation operation, string path)
    {
        foreach (var name in path.Split('/').Where(static part => part.StartsWith('{')).Select(static part => part.Trim('{', '}').Split(':')[0]).Reverse())
        {
            if (!operation.Parameters!.Any(parameter => parameter.Name == name))
            {
                operation.Parameters!.Insert(0, new OpenApiParameter
                {
                    Name = name,
                    In = ParameterLocation.Path,
                    Required = true,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" },
                });
            }
        }
    }

    private static void Describe(OpenApiParameter parameter, string operation, Type? type)
    {
        string[] keys = [$"param.{operation}.{parameter.Name}", $"param.{parameter.Name}"];
        var key = keys.FirstOrDefault(static key => ApiTexts.Find(key) is not null) ?? keys[1];
        parameter.Description = ApiTexts.Find(key);
        if (ChoicesOf(type, parameter.Name!) is { } choices)
        {
            parameter.Schema = new OpenApiSchema { Type = JsonSchemaType.String, Enum = [.. choices.Select(static choice => (JsonNode)choice)] };
        }

        if (ApiTexts.Example(key) is { } example)
        {
            parameter.Example = parameter.Schema is OpenApiSchema { Type: JsonSchemaType.Array } ? new JsonArray(example) : ExampleValues.Read(example, parameter.Schema);
        }
    }

    private static IReadOnlyList<string>? ChoicesOf(Type? type, string name)
    {
        var wanted = type is null ? null : Nullable.GetUnderlyingType(type) ?? type;
        return wanted is { IsGenericType: true } && wanted.GetGenericTypeDefinition() == typeof(Code<>)
            ? Codes.All(wanted.GetGenericArguments()[0])
            : ReportRules.Codes.GetValueOrDefault(name);
    }
}
