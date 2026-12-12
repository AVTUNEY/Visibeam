using System.Globalization;

namespace Visibeam.Domain.Reporting;

public static class PropertyValues
{
    private const string DateFormat = "yyyy-MM-dd";

    public static bool TryNumber(string text, out decimal number) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);

    public static bool TryDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
