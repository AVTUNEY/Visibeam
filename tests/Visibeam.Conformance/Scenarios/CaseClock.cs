using System.Globalization;

namespace Visibeam.Conformance.Scenarios;

public sealed class CaseClock(DateTimeOffset now)
{
    private const string Now = "now";
    private const string StartOfHour = "hour";

    private readonly DateTimeOffset _second = DateTimeOffset.FromUnixTimeSeconds(now.ToUnixTimeSeconds());

    public DateTimeOffset Read(string text)
    {
        if (text.StartsWith(Now, StringComparison.Ordinal))
        {
            return _second + Offset(text[Now.Length..]);
        }

        if (text.StartsWith(StartOfHour, StringComparison.Ordinal))
        {
            return _second.AddSeconds(-(_second.Minute * 60) - _second.Second) + Offset(text[StartOfHour.Length..]);
        }

        return DateTimeOffset.ParseExact(text, "yyyy-MM-dd'T'HH:mm:ssK", CultureInfo.InvariantCulture).ToUniversalTime();
    }

    public static TimeSpan Duration(string text)
    {
        var amount = int.Parse(text.AsSpan(0, text.Length - 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return text[^1] switch
        {
            's' => TimeSpan.FromSeconds(amount),
            'm' => TimeSpan.FromMinutes(amount),
            'h' => TimeSpan.FromHours(amount),
            'd' => TimeSpan.FromDays(amount),
            _ => throw new FormatException($"'{text}' is not a duration such as 90s, 5m, 2h or 1d."),
        };
    }

    private static TimeSpan Offset(string text) => text.Length == 0 ? TimeSpan.Zero : Duration(text);
}
