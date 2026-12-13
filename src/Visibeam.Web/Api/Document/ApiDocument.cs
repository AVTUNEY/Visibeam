namespace Visibeam.Web.Api.Document;

internal static class ApiDocument
{
    public const string Name = "v1";
    public const string Address = $"{KeyApi.Root}{ApiRegistration.Version}/openapi.json";
    private const string Prefix = "api/v1/";

    public static void AddApiDocument(this IServiceCollection services) => services.AddOpenApi(Name, static options =>
    {
        options.ShouldInclude = static endpoint => endpoint.RelativePath?.StartsWith(Prefix, StringComparison.Ordinal) == true;
        options.CreateSchemaReferenceId = static type => SchemaNames.Of(type);
        options.AddSchemaTransformer<AmountSchemas>();
        options.AddOperationTransformer<OperationTexts>();
        options.AddDocumentTransformer<DocumentTexts>();
    });

    public static void MapApiDocument(this WebApplication app) => app.MapOpenApi(Address).CacheOutputNever();

    private static void CacheOutputNever(this IEndpointConventionBuilder endpoint) => endpoint.ExcludeFromDescription();
}
