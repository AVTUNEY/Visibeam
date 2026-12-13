namespace Visibeam.Components.Formatting;

public sealed record CurrencyStyle(string Symbol, int Decimals)
{
    private const int UsualDecimals = 2;

    private static readonly Dictionary<string, string> _symbols = new(StringComparer.Ordinal)
    {
        ["USD"] = "$",
        ["EUR"] = "€",
        ["GBP"] = "£",
        ["GEL"] = "₾",
        ["JPY"] = "¥",
        ["KRW"] = "₩",
        ["INR"] = "₹",
        ["UAH"] = "₴",
        ["TRY"] = "₺",
        ["ILS"] = "₪",
        ["VND"] = "₫",
        ["NGN"] = "₦",
        ["KZT"] = "₸",
        ["AZN"] = "₼",
        ["AMD"] = "֏",
        ["CAD"] = "CA$",
        ["AUD"] = "A$",
        ["NZD"] = "NZ$",
        ["MXN"] = "MX$",
        ["BRL"] = "R$",
        ["HKD"] = "HK$",
    };

    private static readonly Dictionary<string, int> _decimals = new(StringComparer.Ordinal)
    {
        ["JPY"] = 0,
        ["KRW"] = 0,
        ["VND"] = 0,
        ["CLP"] = 0,
        ["ISK"] = 0,
        ["UGX"] = 0,
        ["XAF"] = 0,
        ["XOF"] = 0,
        ["PYG"] = 0,
        ["KWD"] = 3,
        ["BHD"] = 3,
        ["JOD"] = 3,
        ["OMR"] = 3,
        ["TND"] = 3,
        ["IQD"] = 3,
        ["LYD"] = 3,
    };

    public bool IsCode => Symbol.All(char.IsLetter);

    public static CurrencyStyle Of(string code) => new(_symbols.GetValueOrDefault(code, code), _decimals.GetValueOrDefault(code, UsualDecimals));
}
