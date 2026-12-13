using System.ComponentModel;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Visibeam.Domain.Branding;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Document;

internal sealed class DocumentTexts(BrandingOptions branding) : IOpenApiDocumentTransformer
{
    private const string Scheme = "key";

    private static readonly (string Name, string Status)[] _problems =
    [
        ("Invalid", "400"), ("NoKey", "401"), ("Forbidden", "403"), ("NotFound", "404"), ("Conflict", "409"), ("TooManyRequests", "429"), ("Unavailable", "503"),
    ];

    public async Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new() { Title = $"{branding.ProductName} API", Version = "1", Description = ApiTexts.Of("api.about") };
        document.Servers = [new() { Url = "/" }];
        document.Components ??= new();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        document.Components.Schemas[SchemaNames.Problem] = await context.GetOrCreateSchemaAsync(typeof(ApiProblem), null, cancellationToken);
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            [Scheme] = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", Description = ApiTexts.Of("api.key") },
        };
        document.Security = [new() { [new OpenApiSecuritySchemeReference(Scheme, document)] = [] }];
        document.Components.Responses = _problems.ToDictionary(static problem => problem.Name, IOpenApiResponse (problem) => Answer(problem.Status, document));
        document.Tags = document.Tags?.OrderBy(static tag => tag.Name, StringComparer.Ordinal)
            .Select(static tag => new OpenApiTag { Name = tag.Name, Description = ApiTexts.Find($"tag.{tag.Name}") }).ToHashSet();
        foreach (var parameterOnly in document.Components.Schemas.Keys.Where(static name => SchemaTexts.About(name) is null).ToArray())
        {
            document.Components.Schemas.Remove(parameterOnly);
        }

        foreach (var (name, schema) in document.Components.Schemas)
        {
            SchemaTexts.Describe(name, schema);
        }
    }

    private static OpenApiResponse Answer(string status, OpenApiDocument document) => new()
    {
        Description = ApiTexts.Of($"answer.{status}"),
        Headers = status == "429"
            ? new Dictionary<string, IOpenApiHeader>
            {
                ["Retry-After"] = new OpenApiHeader { Description = ApiTexts.Of("header.retry"), Schema = new OpenApiSchema { Type = JsonSchemaType.Integer } },
            }
            : null,
        Content = new Dictionary<string, OpenApiMediaType>
        {
            [ApiProblem.ContentType] = new OpenApiMediaType { Schema = new OpenApiSchemaReference(SchemaNames.Problem, document) },
        },
    };
}
