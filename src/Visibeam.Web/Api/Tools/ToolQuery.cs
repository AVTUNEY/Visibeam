using Microsoft.AspNetCore.WebUtilities;
using Visibeam.Web.Api.Configuration;

namespace Visibeam.Web.Api.Tools;

internal sealed record ToolQuery(string Site, string? Range, string? Compare, string? Zone, string[]? Filters)
{
    private const string Base = "https://tools.invalid/";

    public Uri ToUri(IReadOnlyDictionary<string, string?> choices)
    {
        KeyValuePair<string, string?>[] query =
        [
            new("range", Range), new("compare", Compare), new("zone", Zone), .. choices, .. (Filters ?? []).Select(static filter => KeyValuePair.Create("f", (string?)filter)),
        ];
        return new(QueryHelpers.AddQueryString(Base, query.Where(static item => !string.IsNullOrEmpty(item.Value))));
    }
}
