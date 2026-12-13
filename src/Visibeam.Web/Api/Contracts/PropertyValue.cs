using Visibeam.Domain.Events;

namespace Visibeam.Web.Api.Contracts;

internal sealed record PropertyValue(string Name, PropertyKind Kind, string? Text, double? Number, DateTimeOffset? Date)
{
    public static PropertyValue Of(EventProperty property) =>
        new(property.Key, property.Kind, property.Text, property.Number is { } number ? (double)number : null, property.Date);
}
