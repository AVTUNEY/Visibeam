using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Explaining;

public static class ExplanationQuery
{
    private static readonly FilterField[] _fields =
        [FilterField.Channel, FilterField.Referrer, FilterField.Path, FilterField.Country, FilterField.Device, FilterField.Browser, FilterField.CampaignName];

    public static async Task<Explanation> RunAsync(
        TenantSession session, ReportScope scope, DateRange before, HeadlineMetric metric, SiteKind site, CancellationToken cancellationToken)
    {
        var total = await MovementQuery.TotalAsync(session, scope, before, cancellationToken);
        var values = new List<(FilterField, IReadOnlyList<Movement>)>();
        foreach (var field in _fields.Where(field => total.Before.Visitors > 0 && (site == SiteKind.Website || field != FilterField.Path)))
        {
            values.Add((field, await MovementQuery.RunAsync(session, scope, before, field, metric, cancellationToken)));
        }

        return Explainer.Explain(metric, total, values);
    }
}
