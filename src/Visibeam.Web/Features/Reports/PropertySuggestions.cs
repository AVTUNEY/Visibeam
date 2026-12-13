using Visibeam.Analytics.Properties;

namespace Visibeam.Web.Features.Reports;

public sealed class PropertySuggestions(ReportRunner runner)
{
    private const int MostSuggestions = 12;

    public async Task<IReadOnlyList<PropertyName>> NamesAsync(
        SiteContext context, ReportAddress address, PropertySubject subject, CancellationToken cancellationToken)
    {
        var request = await runner.PrepareAsync(context, address.WithoutAudience(), cancellationToken);
        return await runner.TryAsync(context, session => PropertyNamesQuery.RunAsync(session, request.Scope, subject, cancellationToken), cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<string>> ValuesAsync(
        SiteContext context, ReportAddress address, PropertySubject subject, PropertyKey key, string typed, CancellationToken cancellationToken)
    {
        var request = await runner.PrepareAsync(context, address.WithoutAudience(), cancellationToken);
        return await runner.TryAsync(
            context,
            session => PropertyValueQuery.RunAsync(session, request.Scope, subject, key, typed, MostSuggestions, cancellationToken),
            cancellationToken) ?? [];
    }
}
