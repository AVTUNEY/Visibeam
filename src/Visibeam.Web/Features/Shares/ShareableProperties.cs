using Visibeam.Analytics.Properties;
using Visibeam.Domain.Boards;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sharing;
using Visibeam.Storage.Boards;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Shares;

public sealed class ShareableProperties(SiteContexts contexts, ReportRunner runner, BoardService boards, SavedReportService reports)
{
    public Task<IReadOnlyList<string>> FindAsync(ShareSubject subject, CancellationToken cancellationToken) =>
        subject.IsSite ? OfSiteAsync(subject, cancellationToken) : OfBoardAsync(subject, cancellationToken);

    public async Task<BoardLayout> ReleasedAsync(WorkspaceAccess access, BoardLayout layout, CancellationToken cancellationToken) =>
        SharedParts.Released(layout, access.Share?.Properties ?? [], await ConditionsAsync(access, layout, cancellationToken));

    private async Task<IReadOnlyList<string>> OfSiteAsync(ShareSubject subject, CancellationToken cancellationToken)
    {
        if (await contexts.OpenAsync(subject.Access, subject.Target.Id, subject.ZoneId, cancellationToken) is not { } context)
        {
            return [];
        }

        var recent = new ReportAddress { Path = subject.Page, Range = RangeSelection.Of(RangePreset.Last12Months) };
        var request = await runner.PrepareAsync(context, recent, cancellationToken);
        var names = await runner.TryAsync(context, session => PropertyNamesQuery.RunAsync(session, request.Scope, PropertySubject.Events(null), cancellationToken), cancellationToken);
        return [.. (names ?? []).Select(static name => name.Key)];
    }

    private async Task<IReadOnlyList<string>> OfBoardAsync(ShareSubject subject, CancellationToken cancellationToken)
    {
        if (await boards.FindAsync(subject.Access, subject.Target.Id, cancellationToken) is not { } board)
        {
            return [];
        }

        var conditions = await ConditionsAsync(subject.Access, board.Layout, cancellationToken);
        return [.. board.Layout.Parts.SelectMany(part => SharedParts.PropertiesOf(part, conditions))];
    }

    private Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> ConditionsAsync(WorkspaceAccess access, BoardLayout layout, CancellationToken cancellationToken) =>
        reports.PropertiesAsync(access, [.. layout.Parts.Select(static part => part.ReportId).OfType<Guid>()], cancellationToken);
}
