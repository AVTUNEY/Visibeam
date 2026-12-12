using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Headline;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Breakdown;

public sealed class BreakdownLoader(ReportRunner runner, IStringLocalizer<Text> text)
{
    public async Task<BreakdownData> LoadAsync(ReportRequest request, BreakdownChoices choices, CancellationToken cancellationToken)
    {
        var breakdown = choices.Request(new(text));
        var headline = runner.TryAsync(
            request.Context, session => HeadlineQuery.RunAsync(session, request.Scope, cancellationToken), cancellationToken);
        var result = runner.TryAsync(
            request.Context, session => BreakdownQuery.RunAsync(session, request.Scope, breakdown, cancellationToken), cancellationToken);
        return new(choices.Fields, await headline, await result);
    }
}
