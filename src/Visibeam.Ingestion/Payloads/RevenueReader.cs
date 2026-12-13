using System.Globalization;
using Visibeam.Domain.Events;
using Visibeam.Domain.Text;
using Visibeam.Ingestion.Events;

namespace Visibeam.Ingestion.Payloads;

internal static class RevenueReader
{
    private const string AmountKey = "revenue";
    private const string CurrencyKey = "currency";
    private const int StoredDecimals = 4;
    private const decimal AmountLimit = 100_000_000_000_000m;

    public static RevenueAmount? Read(List<EventProperty> properties)
    {
        decimal? amount = null;
        string? currency = null;
        foreach (var property in properties)
        {
            if (property.Key == AmountKey)
            {
                amount = property.Number ?? ParseAmount(property.Text);
            }
            else if (property.Key == CurrencyKey)
            {
                currency = SafeText.Clean(property.Text?.Trim().ToUpperInvariant(), FieldLengths.Currency);
            }
        }

        return amount is > 0 and < AmountLimit && currency is not null ? new(amount.Value, currency) : null;
    }

    private static decimal? ParseAmount(string? text) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var amount)
            ? Math.Round(amount, StoredDecimals, MidpointRounding.AwayFromZero)
            : null;
}
