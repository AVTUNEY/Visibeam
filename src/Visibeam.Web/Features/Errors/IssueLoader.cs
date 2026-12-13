using Visibeam.Analytics.Errors;
using Visibeam.Web.Features.Replays;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Errors;

public sealed class IssueLoader(ReportRunner runner, ReplayLoader replays)
{
    public async Task<IssueData> LoadAsync(ReportRequest request, Guid issueId, CancellationToken cancellationToken)
    {
        var context = request.Context;
        var lookup = await runner.TryAsync(context, session => IssueQuery.RunAsync(session, context.Site.Id, issueId, cancellationToken), cancellationToken);
        if (lookup is { Issue: null })
        {
            return new() { IsMissing = true };
        }

        var choices = new ErrorChoices(request.Address);
        var filter = new ErrorFilter { Issue = issueId };
        var totals = runner.TotalsAsync(request, request.Scope, filter, cancellationToken);
        var totalsBefore = runner.TotalsAsync(request, request.Before, filter, cancellationToken);
        var series = runner.SeriesAsync(request, request.Scope, filter, cancellationToken);
        var seriesBefore = runner.SeriesAsync(request, request.Before, filter, cancellationToken);
        var occurrences = runner.TryAsync(
            context,
            session => OccurrenceListQuery.RunAsync(session, request.Scope, filter, choices.Page(ErrorChoices.OccurrencesPerPage), cancellationToken),
            cancellationToken);
        var occurrence = runner.TryAsync(
            context, session => OccurrenceQuery.RunAsync(session, request.Scope, filter, choices.Occurrence, cancellationToken), cancellationToken);
        var shown = await occurrence;
        var recording = shown?.Occurrence is { } item ? await replays.FindAsync(context, item.VisitId, cancellationToken) : null;
        return new()
        {
            Issue = lookup?.Issue,
            Totals = await totals,
            TotalsBefore = await totalsBefore,
            Series = await series,
            SeriesBefore = await seriesBefore,
            Occurrences = await occurrences,
            Occurrence = shown,
            Recording = recording?.Recording,
        };
    }
}
