using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Document;

internal static class SchemaNames
{
    public const string Problem = "Problem";

    private static readonly string[] _endings = ["SeriesPoint", "Point", "Row", "Details", "Numbers"];

    public static IReadOnlyList<string> Suffixes { get; } = ["Comparison", "List", "Report", "Page", "Series"];

    public static string? Of(JsonTypeInfo info)
    {
        var type = Nullable.GetUnderlyingType(info.Type) ?? info.Type;
        if (type == typeof(ApiProblem))
        {
            return Problem;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Code<>))
        {
            return null;
        }

        return type.IsGenericType && type.Namespace == typeof(Period).Namespace
            ? NameOf(type)
            : OpenApiOptions.CreateDefaultSchemaReferenceId(info);
    }

    private static string NameOf(Type type) =>
        type.IsGenericType ? $"{Short(NameOf(type.GetGenericArguments()[0]))}{Suffix(type.GetGenericTypeDefinition())}" : type.Name;

    private static string Short(string name) =>
        _endings.FirstOrDefault(ending => name.EndsWith(ending, StringComparison.Ordinal)) is { } ending ? name[..^ending.Length] : name;

    private static string Suffix(Type type) =>
        type == typeof(Answer<>) ? Suffixes[0]
        : type == typeof(Listing<>) ? Suffixes[1]
        : type == typeof(Rows<>) ? Suffixes[2]
        : type == typeof(TablePage<>) ? Suffixes[3]
        : Suffixes[4];
}
