using System.Text.Json;
using Microsoft.Extensions.Localization;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Events;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Properties;

public static class PropertyText
{
    public static string Of(EventProperty property, ReportFormat format, IStringLocalizer<Text> text) => property.Kind switch
    {
        PropertyKind.Number => property.Number is { } number ? format.Exact(number) : "",
        PropertyKind.Date => property.Date is { } date ? format.Timestamp(date) : "",
        PropertyKind.Boolean => YesOrNo(property.Text ?? "", text),
        PropertyKind.List => Items(property.Text),
        _ => property.Text ?? "",
    };

    public static string YesOrNo(string value, IStringLocalizer<Text> text) => value switch
    {
        "true" => text["ValueYes"],
        "false" => text["ValueNo"],
        _ => value,
    };

    private static string Items(string? json)
    {
        if (json is null)
        {
            return "";
        }

        try
        {
            using var list = JsonDocument.Parse(json);
            return list.RootElement.ValueKind == JsonValueKind.Array ? string.Join(", ", list.RootElement.EnumerateArray()) : json;
        }
        catch (JsonException)
        {
            return json;
        }
    }
}
