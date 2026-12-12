using System.Globalization;

namespace Visibeam.Web.Features.Export;

public static class CsvText
{
    private const string Harmless = "'";

    private static readonly char[] _formulaStarts = ['=', '+', '-', '@', '\t', '\r'];

    public static string Words(string text)
    {
        var safe = text.Length > 0 && _formulaStarts.Contains(text[0]) ? Harmless + text : text;
        return $"\"{safe.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    public static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    public static string Number(double? value) => value?.ToString("0.####", CultureInfo.InvariantCulture) ?? "";
}
