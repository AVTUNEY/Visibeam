using System.Globalization;
using System.Text.Json;
using Visibeam.Analytics.Attribution;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceGrowth(Func<string, Task<JsonElement>> get, string query, bool isCompared, BucketUnit unit, BucketLabels labels, NameRules names)
{
    private const int MostRows = 500;

    private static readonly (string Code, FilterField Field, AttributionSource Source)[] _campaigns =
    [
        ("utm_source", FilterField.CampaignSource, AttributionSource.CampaignSource),
        ("utm_medium", FilterField.CampaignMedium, AttributionSource.CampaignMedium),
        ("utm_campaign", FilterField.CampaignName, AttributionSource.CampaignName),
        ("utm_content", FilterField.CampaignContent, AttributionSource.CampaignContent),
        ("utm_term", FilterField.CampaignTerm, AttributionSource.CampaignTerm),
    ];

    private static readonly FilterField[] _revenueFields = [FilterField.Referrer, FilterField.Channel, FilterField.Country, FilterField.Region];

    private readonly EventFacts _facts = new();

    public async Task<EventFacts> ReadAsync(GrowthRequest request)
    {
        if (request.WantsCampaigns)
        {
            foreach (var (code, field, _) in _campaigns)
            {
                foreach (var row in (await get($"utm/metrics?{query}&type={code}")).EnumerateArray())
                {
                    _facts.Add($"campaigns.{field}[{Text(row, "utm")}]", Number(row, "views"));
                }
            }
        }

        if (request.Currency is { } currency)
        {
            await AddRevenueAsync($"{query}&currency={currency}");
        }

        if (request.Conversion is { } conversion)
        {
            await AddAttributionAsync(conversion);
        }

        return _facts;
    }

    private async Task AddRevenueAsync(string priced)
    {
        var totals = await get($"revenue/stats?{priced}");
        AddTotals("revenue", totals);
        if (isCompared)
        {
            AddTotals("revenue.before", totals.GetProperty("comparison"));
        }

        foreach (var row in (await get($"revenue/chart?{priced}")).GetProperty("chart").EnumerateArray())
        {
            var key = $"revenue[{Text(row, "x")}, {labels.FromReference(Text(row, "t"), unit)}]";
            _facts.Add($"{key}.sum", Number(row, "y"));
            _facts.Add($"{key}.orders", Number(row, "count"));
        }

        foreach (var field in _revenueFields)
        {
            foreach (var row in (await get($"revenue/metrics?{priced}&type={$"{field}".ToLowerInvariant()}")).EnumerateArray())
            {
                var value = names.For(field).ToOurs(Text(row, "name"));
                var country = Text(row, "country");
                _facts.Add($"revenue.{field}[{(country.Length == 0 ? value : $"{value}, {country}")}]", Number(row, "value"));
            }
        }

        var buyers = await get($"revenue/sessions?{priced}&pageSize={MostRows}");
        _facts.Add("revenue.listed", Number(buyers, "count"));
        foreach (var (position, row) in buyers.GetProperty("data").EnumerateArray().Index())
        {
            _facts.Add($"revenue.buyer[{position + 1}]", $"{names.For(FilterField.Browser).ToOurs(Text(row, "browser"))}, {Text(row, "country")}");
        }
    }

    private void AddTotals(string name, JsonElement totals)
    {
        _facts.Add($"{name}.sum", Number(totals, "sum"));
        _facts.Add($"{name}.orders", Number(totals, "count"));
        _facts.Add($"{name}.buyers", Number(totals, "unique_count"));
        _facts.Add($"{name}.average", decimal.Round(Number(totals, "average"), EventFacts.ComparedDecimals));
        _facts.Add($"{name}.perVisitor", decimal.Round(Number(totals, "arpu"), EventFacts.ComparedDecimals));
    }

    private async Task AddAttributionAsync(Conversion conversion)
    {
        var chosen = $"{query}&type={(conversion.Kind == ConversionKind.Page ? "path" : "event")}&step={Uri.EscapeDataString(conversion.Value)}";
        foreach (var (model, code) in new[] { (AttributionModel.First, "first-click"), (AttributionModel.Last, "last-click") })
        {
            var result = await get($"attribution?{chosen}&model={code}");
            var totals = result.GetProperty("total");
            _facts.Add($"{model}.conversions", Number(totals, "pageviews"));
            _facts.Add($"{model}.visitors", Number(totals, "visitors"));
            _facts.Add($"{model}.visits", Number(totals, "visits"));
            AddSource(result, "referrer", $"{model}.{AttributionSource.Referrer}", static name => name);
            AddSource(result, "paidAds", $"{model}.{AttributionSource.AdPlatform}", names.AdPlatforms.ToOurs);
            foreach (var (column, _, source) in _campaigns)
            {
                AddSource(result, column, $"{model}.{source}", static name => name);
            }
        }
    }

    private void AddSource(JsonElement result, string list, string name, Func<string, string> ours)
    {
        foreach (var row in result.GetProperty(list).EnumerateArray())
        {
            _facts.Add($"{name}[{ours(Text(row, "name"))}]", Number(row, "value"));
        }
    }

    private static string Text(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private static decimal Number(JsonElement row, string name) => row.GetProperty(name) switch
    {
        { ValueKind: JsonValueKind.String } text => decimal.Parse(text.GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture),
        { ValueKind: JsonValueKind.Number } number => number.GetDecimal(),
        _ => 0,
    };
}
