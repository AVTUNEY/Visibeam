using Visibeam.Analytics.Errors;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Errors;

internal static class ErrorNumbers
{
    public static Task<ErrorTotals?> TotalsAsync(
        this ReportRunner runner, ReportRequest request, ReportScope? scope, ErrorFilter filter, CancellationToken cancellationToken) => scope is null
        ? Task.FromResult<ErrorTotals?>(null)
        : runner.TryAsync(request.Context, session => ErrorTotalsQuery.RunAsync(session, scope, filter, cancellationToken), cancellationToken);

    public static Task<IReadOnlyList<ErrorPoint>?> SeriesAsync(
        this ReportRunner runner, ReportRequest request, ReportScope? scope, ErrorFilter filter, CancellationToken cancellationToken) => scope is null
        ? Task.FromResult<IReadOnlyList<ErrorPoint>?>(null)
        : runner.TryAsync(request.Context, session => ErrorSeriesQuery.RunAsync(session, scope, filter, request.Unit, cancellationToken), cancellationToken);
}
