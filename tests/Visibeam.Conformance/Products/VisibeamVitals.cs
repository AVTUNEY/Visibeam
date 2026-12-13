using Visibeam.Analytics.Vitals;
using Visibeam.Conformance.Comparing;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Conformance.Products;

internal sealed class VisibeamVitals(TenantSession session, ReportScope scope, BucketUnit unit, BucketLabels labels, CancellationToken cancellationToken)
{
    private const int MostRows = 500;

    private readonly EventFacts _facts = new();

    public async Task<EventFacts> ReadAsync()
    {
        foreach (var summary in await VitalsSummaryQuery.RunAsync(session, scope, cancellationToken))
        {
            Add(VitalFacts.Code(summary.Vital), summary.Spread);
            if (summary.Vital == WebVital.Lcp)
            {
                _facts.Add("lcp.measured", summary.Spread.Measured);
            }

            await AddSeriesAsync(summary.Vital);
            await AddListsAsync(summary.Vital);
        }

        return _facts;
    }

    private async Task AddSeriesAsync(WebVital vital)
    {
        var points = await VitalsSeriesQuery.RunAsync(session, scope, vital, unit, cancellationToken);
        foreach (var (label, point) in labels.FromInstants(points.Select(static point => point.At), scope.TimeZone, unit).Zip(points))
        {
            Add($"{VitalFacts.Code(vital)}[{label}]", point.Spread);
        }
    }

    private async Task AddListsAsync(WebVital vital)
    {
        foreach (var field in VitalFacts.Fields)
        {
            foreach (var row in await VitalsListQuery.RunAsync(session, scope, vital, field, VitalOrder.Slowest, MostRows, cancellationToken))
            {
                var name = $"{VitalFacts.Code(vital)}.{VitalFacts.Code(field)}[{row.Value}]";
                Add(name, row.Spread);
                _facts.Add($"{name}.measured", row.Spread.Measured);
            }
        }
    }

    private void Add(string name, VitalSpread spread) => _facts.AddSpread(name, spread.Median, spread.Typical, spread.Slowest);
}
