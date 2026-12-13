using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Boards;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Boards;

internal static class BoardRules
{
    public const int LongestName = 100;
    public const int LongestDescription = 500;
    public const int MostBoards = 100;

    public static BoardProblem Check(BoardDraft draft) =>
        draft.Name.Trim().Length is 0 or > LongestName ? BoardProblem.NameRequired
        : draft.Description.Trim().Length > LongestDescription ? BoardProblem.DescriptionTooLong
        : Check(draft.Layout);

    public static BoardProblem Check(BoardLayout layout) =>
        layout.Parts.Count > BoardLayout.MostParts ? BoardProblem.TooManyParts
        : !layout.Parts.All(BoardPartRules.IsComplete) || layout.Parts.DistinctBy(static part => part.Id).Count() != layout.Parts.Count ? BoardProblem.PartIncomplete
        : BoardProblem.None;

    public static async Task<BoardProblem> CheckPlacesAsync(
        ConfigurationContext configuration, BoardLayout layout, BoardLayout? stored, CancellationToken cancellationToken)
    {
        var known = stored?.Parts.ToLookup(static part => (part.SiteId, part.ReportId));
        var added = layout.Parts.Where(part => part.SiteId is not null && known?.Contains((part.SiteId, part.ReportId)) != true).ToArray();
        var siteIds = added.Select(static part => part.SiteId!.Value).Distinct().ToArray();
        var reportIds = added.Where(static part => part.ReportId is not null).Select(static part => part.ReportId!.Value).Distinct().ToArray();
        var sites = await configuration.Sites.Where(site => siteIds.Contains(site.Id)).ToDictionaryAsync(static site => site.Id, static site => site.Kind, cancellationToken);
        var reports = await configuration.SavedReports.AsNoTracking().Where(report => reportIds.Contains(report.Id)).ToListAsync(cancellationToken);
        return added.All(part => sites.TryGetValue(part.SiteId!.Value, out var kind) && BoardPartRules.IsSuited(part, kind) && Has(part, reports))
            ? BoardProblem.None
            : BoardProblem.PartForeign;
    }

    private static bool Has(BoardPart part, List<SavedReport> reports) =>
        part.ReportId is not { } id || reports.Any(report => report.Id == id && report.SiteId == part.SiteId && report.Kind == KindOf(part));

    private static SavedReportKind? KindOf(BoardPart part) => part.Kind switch
    {
        BoardPartKind.Goal => SavedReportKind.Goal,
        BoardPartKind.Funnel => SavedReportKind.Funnel,
        _ => null,
    };
}
