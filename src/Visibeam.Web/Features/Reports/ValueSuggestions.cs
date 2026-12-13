using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Values;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Reports;

public sealed class ValueSuggestions(ReportRunner runner, IStringLocalizer<Text> text)
{
    private const int MostSuggestions = 12;

    public static TimeSpan Pause { get; } = TimeSpan.FromMilliseconds(150);

    public async Task<IReadOnlyList<ValueSuggestion>> FindAsync(
        SiteContext context, ReportAddress wanted, FilterField field, string typed, CancellationToken cancellationToken)
    {
        var address = context.Limit(wanted);
        if (!address.AllowsFilters || !address.Shows(field))
        {
            return [];
        }

        var request = await runner.PrepareAsync(context, address.WithoutAudience(), cancellationToken);
        var names = new ValueNames(text);
        var codes = names.Matching(field, typed.Trim());
        var values = await runner.TryAsync(
            context, session => ValueQuery.RunAsync(session, request.Scope, field, typed, codes, MostSuggestions, cancellationToken), cancellationToken);
        return [.. (values ?? []).Select(value => new ValueSuggestion(value, names.Of(field, value)))];
    }
}
