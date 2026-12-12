using Visibeam.Analytics.Attribution;
using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Revenue;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Conformance.Products;

internal sealed class VisibeamGrowth(
    TenantSession session, ReportScope scope, DateRange? compared, BucketUnit unit, BucketLabels labels, CancellationToken cancellationToken)
{
    private const int MostRows = 500;

    private static readonly FilterField[] _campaigns =
        [FilterField.CampaignSource, FilterField.CampaignMedium, FilterField.CampaignName, FilterField.CampaignContent, FilterField.CampaignTerm];

    private static readonly FilterField[] _revenueFields = [FilterField.Referrer, FilterField.Channel, FilterField.Country, FilterField.Region];

    private readonly EventFacts _facts = new();

    public async Task<EventFacts> ReadAsync(GrowthRequest request)
    {
        if (request.WantsCampaigns)
        {
            await AddCampaignsAsync();
        }

        if (request.Currency is { } currency)
        {
            await AddRevenueAsync(new(currency));
        }

        if (request.Conversion is { } conversion)
        {
            await AddAttributionAsync(conversion);
        }

        return _facts;
    }

    private async Task AddCampaignsAsync()
    {
        foreach (var field in _campaigns)
        {
            foreach (var row in (await BreakdownQuery.RunAsync(session, scope, new(new([field])), cancellationToken)).Rows)
            {
                _facts.Add($"campaigns.{field}[{row.Key.Values[0]}]", row.Numbers.Views);
            }
        }
    }

    private async Task AddRevenueAsync(RevenueRequest request)
    {
        AddTotals("revenue", await RevenueTotalsQuery.RunAsync(session, scope, request, cancellationToken));
        if (compared is { } earlier)
        {
            AddTotals("revenue.before", await RevenueTotalsQuery.RunAsync(session, scope with { Range = earlier }, request, cancellationToken));
        }

        foreach (var name in await RevenueEventsQuery.RunAsync(session, scope, request.Currency, MostRows, cancellationToken))
        {
            var points = await RevenueSeriesQuery.RunAsync(session, scope, request with { Event = name.Name }, unit, cancellationToken);
            foreach (var (label, point) in labels.FromInstants(points.Select(static point => point.At), scope.TimeZone, unit).Zip(points))
            {
                _facts.Add($"revenue[{name.Name}, {label}].sum", point.Sum);
                _facts.Add($"revenue[{name.Name}, {label}].orders", point.Orders);
            }
        }

        foreach (var field in _revenueFields)
        {
            foreach (var row in await RevenueBreakdownQuery.RunAsync(session, scope, request, field, MostRows, cancellationToken))
            {
                var value = field == FilterField.Channel ? $"{Enum.Parse<Channel>(row.Value)}" : row.Value;
                _facts.Add($"revenue.{field}[{(row.Country is null ? value : $"{value}, {row.Country}")}]", row.Sum);
            }
        }

        var buyers = await RevenueBuyersQuery.RunAsync(session, scope, new(request, new(1, MostRows)), cancellationToken);
        _facts.Add("revenue.listed", buyers.Total);
        foreach (var (position, row) in buyers.Rows.Index())
        {
            _facts.Add($"revenue.buyer[{position + 1}]", $"{row.Visitor.Browser}, {row.Visitor.Country}");
        }
    }

    private void AddTotals(string name, RevenueTotals totals)
    {
        _facts.Add($"{name}.sum", totals.Sum);
        _facts.Add($"{name}.orders", totals.Orders);
        _facts.Add($"{name}.buyers", totals.Buyers);
        _facts.Add($"{name}.average", decimal.Round(totals.Average ?? 0, EventFacts.ComparedDecimals));
        _facts.Add($"{name}.perVisitor", decimal.Round(totals.PerVisitor ?? 0, EventFacts.ComparedDecimals));
    }

    private async Task AddAttributionAsync(Conversion conversion)
    {
        foreach (var model in Enum.GetValues<AttributionModel>())
        {
            var result = await AttributionQuery.RunAsync(session, scope, conversion, model, MostRows, cancellationToken);
            _facts.Add($"{model}.conversions", result.Conversions);
            _facts.Add($"{model}.visitors", result.Visitors);
            _facts.Add($"{model}.visits", result.Visits);
            foreach (var row in result.Rows)
            {
                _facts.Add($"{model}.{row.Source}[{row.Value}]", row.Visitors);
            }
        }
    }
}
