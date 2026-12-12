using Visibeam.Domain.Events;

namespace Visibeam.Domain.Reporting;

public static class PropertyFilterCode
{
    private const char Separator = ':';
    private const int Parts = 5;

    public static string Format(PropertyFilter filter) => string.Join(
        Separator, Name(filter.Owner), Name(filter.Kind), Name(filter.Operator), Uri.EscapeDataString(filter.Key), Uri.EscapeDataString(filter.Value));

    public static PropertyFilter? Parse(string? code)
    {
        if (code?.Split(Separator, Parts) is not [var owner, var kind, var name, var key, var value]
            || !TryName<PropertyOwner>(owner, out var knownOwner)
            || !TryName<PropertyKind>(kind, out var knownKind)
            || !TryName<PropertyOperator>(name, out var knownOperator))
        {
            return null;
        }

        var filter = new PropertyFilter(knownOwner, Uri.UnescapeDataString(key), knownKind, knownOperator, Uri.UnescapeDataString(value));
        return filter.IsValid ? filter : null;
    }

    private static string Name<T>(T value)
        where T : struct, Enum => value.ToString().ToLowerInvariant();

    private static bool TryName<T>(string text, out T value)
        where T : struct, Enum
    {
        value = default;
        return text.Length > 0 && char.IsAsciiLetter(text[0]) && Enum.TryParse(text, ignoreCase: true, out value) && Enum.IsDefined(value);
    }
}
