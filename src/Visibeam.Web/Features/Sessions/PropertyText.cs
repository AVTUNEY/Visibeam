using System.Text.Json;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Sessions;

public static class PropertyText
{
    private const string NoValue = "–";

    public static string Of(EventProperty property, ReportFormat format) => property switch
    {
        { Kind: PropertyKind.Number, Number: { } number } => format.Exact(number),
        { Kind: PropertyKind.Date, Date: { } date } => format.Moment(date, BucketUnit.Minute),
        { Kind: PropertyKind.List, Text: { } list } => Items(list),
        { Text: { Length: > 0 } text } => text,
        _ => NoValue,
    };

    private static string Items(string json)
    {
        try
        {
            using var list = JsonDocument.Parse(json);
            return list.RootElement.ValueKind == JsonValueKind.Array
                ? string.Join(", ", list.RootElement.EnumerateArray().Select(static item => item.ToString()))
                : json;
        }
        catch (JsonException)
        {
            return json;
        }
    }
}
