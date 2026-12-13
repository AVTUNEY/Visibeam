namespace Visibeam.Web.Api;

internal readonly record struct Code<T>(T Value)
    where T : struct, Enum
{
    public static bool TryParse(string? text, IFormatProvider? provider, out Code<T> code)
    {
        T[] known = [.. Enum.GetValues<T>().Where(value => string.Equals(Codes.Of(value), text, StringComparison.OrdinalIgnoreCase))];
        code = known.Length == 1 ? new(known[0]) : default;
        return known.Length == 1;
    }

    public override string ToString() => Codes.Of(Value);
}
