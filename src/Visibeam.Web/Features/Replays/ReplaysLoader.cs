using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Recording;
using Visibeam.Storage.Recording;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Sessions;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Replays;

public sealed class ReplaysLoader(ReportRunner runner, RecorderService recorders, IStringLocalizer<Text> text)
{
    public async Task<ReplaysData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (context, choices) = (request.Context, new ReplayChoices(request.Address));
        var search = new RecordingSearch
        {
            Visitor = SessionSearches.For(choices.Find, text),
            Text = choices.Find.Length == 0 ? null : choices.Find,
            LeastSeconds = choices.LeastSeconds,
            IsSaved = choices.IsSaved,
        };
        var recorder = runner.TryAsync(() => recorders.FindAsync(context.Access, context.Site.Id, cancellationToken));
        var list = runner.TryAsync(
            context,
            session => RecordingListQuery.RunAsync(session, choices.Scope(request), search, new PageRequest(choices.Page, ReplayChoices.RowsPerPage), cancellationToken),
            cancellationToken);
        return new(await list, await recorder);
    }
}
