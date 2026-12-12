using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Sessions;
using Visibeam.Analytics.Weekly;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Sessions;

public sealed class SessionsLoader(ReportRunner runner, IStringLocalizer<Text> text)
{
    public const int RowsPerPage = 50;

    public async Task<SessionsData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (context, scope, before) = (request.Context, request.Scope, request.Before);
        var choices = new SessionsChoices(request.Address);
        var totals = runner.TryAsync(context, session => SessionTotalsQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        var totalsBefore = before is null ? null : runner.TryAsync(context, session => SessionTotalsQuery.RunAsync(session, before, cancellationToken), cancellationToken);
        var weekly = runner.TryAsync(context, session => WeeklyQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        var (list, page) = await ListAsync(request, SessionSearches.For(choices.Find, text), choices.Page, cancellationToken);
        return new()
        {
            Totals = await totals,
            TotalsBefore = totalsBefore is null ? null : await totalsBefore,
            Weekly = await weekly,
            List = list,
            Page = page,
        };
    }

    private async Task<(SessionPage? List, int Page)> ListAsync(ReportRequest request, SessionSearch? search, int page, CancellationToken cancellationToken)
    {
        var list = await LoadPageAsync(page);
        if (list is not { Rows.Count: 0, Total: > 0 })
        {
            return (list, page);
        }

        var last = (int)((list.Total + RowsPerPage - 1) / RowsPerPage);
        return (await LoadPageAsync(last), last);

        Task<SessionPage?> LoadPageAsync(int number) => runner.TryAsync(
            request.Context,
            session => SessionListQuery.RunAsync(session, request.Scope, search, new PageRequest(number, RowsPerPage), cancellationToken),
            cancellationToken);
    }
}
