using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Changes;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Compare;

public sealed class CompareLoader(ReportRunner runner, IStringLocalizer<Text> text)
{
    public async Task<CompareData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var choices = new CompareChoices(request.Address);
        var data = new CompareData(choices.Field, choices.Metric);
        if (request.Before is not { } before)
        {
            return data;
        }

        var (context, scope, unit) = (request.Context, request.Scope, request.Unit);
        var changes = choices.Request(new(text));
        var now = HeadlineAsync(scope);
        var earlier = HeadlineAsync(before);
        var series = SeriesAsync(scope);
        var seriesBefore = SeriesAsync(before);
        var rows = runner.TryAsync(context, session => ChangeQuery.RunAsync(session, scope, before.Range, changes, cancellationToken), cancellationToken);
        return data with { Now = await now, Before = await earlier, Series = await series, SeriesBefore = await seriesBefore, Changes = await rows };

        Task<HeadlineResult?> HeadlineAsync(ReportScope part) =>
            runner.TryAsync(context, session => HeadlineQuery.RunAsync(session, part, cancellationToken), cancellationToken);

        Task<IReadOnlyList<SeriesPoint>?> SeriesAsync(ReportScope part) =>
            runner.TryAsync(context, session => SeriesQuery.RunAsync(session, part, unit, cancellationToken), cancellationToken);
    }
}
