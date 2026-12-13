using Visibeam.Domain.Audiences;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Audiences;

public sealed class AudienceChoices(ReportAddress address, SiteContext context)
{
    private const string NewKey = "new";
    private const string EditKey = "edit";

    private static readonly IReadOnlyList<AudienceKind> _kinds = [AudienceKind.Segment, AudienceKind.Cohort];

    public Audience? Edited => context.Access.CanManageSites && Guid.TryParse(address.Choice(EditKey), out var id)
        ? context.Audiences.FirstOrDefault(audience => audience.Id == id)
        : null;

    public bool IsEditing => Edited is not null || (context.Access.CanManageSites && address.Choice(NewKey) is not null);

    public AudienceKind Kind => Edited?.Kind ?? address.Choice(NewKey, _kinds);

    public string ListUrl => Plain().On(SiteSection.Audiences.Path(context)).Url;

    public string NewUrl(AudienceKind kind) =>
        (address.On(SiteSection.Audiences.Path(context)) with { Segment = null, Cohort = null, Filters = address.Filters with { ExcludeBounces = false } }).Choose(NewKey, kind.ToString().ToLowerInvariant()).Url;

    public string EditUrl(Audience audience) =>
        (Plain().On(SiteSection.Audiences.Path(context)) with { Filters = audience.Definition.ToFilters() }).Choose(EditKey, audience.Id.ToString()).Url;

    public string ReportUrl(Audience audience)
    {
        var report = Plain().On(SiteSection.Overview.Path(context));
        return (audience.Kind == AudienceKind.Segment ? report with { Segment = audience.Id } : report with { Cohort = audience.Id }).Url;
    }

    private ReportAddress Plain() => address.WithoutAudience() with { Range = RangeSelection.Default };
}
