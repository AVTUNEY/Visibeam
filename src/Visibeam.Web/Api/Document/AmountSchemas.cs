using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Visibeam.Web.Api.Document;

internal sealed class AmountSchemas : IOpenApiSchemaTransformer
{
    private const string Pattern = "^-?\\d+\\.\\d{2,8}$";

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.JsonTypeInfo.Type == typeof(decimal) || context.JsonTypeInfo.Type == typeof(decimal?))
        {
            schema.Type = JsonSchemaType.String | (context.JsonTypeInfo.Type == typeof(decimal?) ? JsonSchemaType.Null : default);
            schema.Format = "decimal";
            schema.Pattern = Pattern;
        }

        return Task.CompletedTask;
    }
}
