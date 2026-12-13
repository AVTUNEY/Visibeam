using Visibeam.Analytics.Errors;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Errors;

public sealed class ErrorsLoader(ReportRunner runner)
{
    private const int MostValues = 100;

    public async Task<ErrorsData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var choices = new ErrorChoices(request.Address);
        var filter = choices.Filter;
        var totals = runner.TotalsAsync(request, request.Scope, filter, cancellationToken);
        var totalsBefore = runner.TotalsAsync(request, request.Before, filter, cancellationToken);
        var series = runner.SeriesAsync(request, request.Scope, filter, cancellationToken);
        var seriesBefore = runner.SeriesAsync(request, request.Before, filter, cancellationToken);
        var releases = LoadValuesAsync(request, filter with { Release = null }, ErrorField.Release, cancellationToken);
        var environments = LoadValuesAsync(request, filter with { Environment = null }, ErrorField.Environment, cancellationToken);
        var issues = runner.TryAsync(
            request.Context,
            session => IssueListQuery.RunAsync(
                session, request.Scope, filter, choices.Order, choices.IsAscending, choices.Page(TableChoices.RowsPerPage), cancellationToken),
            cancellationToken);
        return new()
        {
            Totals = await totals,
            TotalsBefore = await totalsBefore,
            Series = await series,
            SeriesBefore = await seriesBefore,
            Issues = await issues,
            Releases = await releases,
            Environments = await environments,
        };
    }

    private Task<IReadOnlyList<ErrorValue>?> LoadValuesAsync(
        ReportRequest request, ErrorFilter filter, ErrorField field, CancellationToken cancellationToken) => runner.TryAsync(
        request.Context, session => ErrorValuesQuery.RunAsync(session, request.Scope, filter, field, MostValues, cancellationToken), cancellationToken);
}
