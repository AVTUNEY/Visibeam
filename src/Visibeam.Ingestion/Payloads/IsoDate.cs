using System.Globalization;

namespace Visibeam.Ingestion.Payloads;

internal static class IsoDate
{
    private const int ShortestLength = 19;
    private const int LongestLength = 29;

    private static readonly string[] _formats =
    [
        "yyyy-MM-dd'T'HH:mm:ss",
        "yyyy-MM-dd'T'HH:mm:ss'Z'",
        "yyyy-MM-dd'T'HH:mm:sszzz",
        "yyyy-MM-dd'T'HH:mm:ss.fff",
        "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.fffzzz",
    ];

    public static bool TryParse(string text, out DateTimeOffset date)
    {
        date = default;
        return text.Length is >= ShortestLength and <= LongestLength
            && text[10] == 'T'
            && DateTimeOffset.TryParseExact(
                text, _formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out date);
    }
}
