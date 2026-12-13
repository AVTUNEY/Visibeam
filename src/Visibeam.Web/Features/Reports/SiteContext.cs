using Visibeam.Analytics.Lists;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Audiences;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Shares;

namespace Visibeam.Web.Features.Reports;

public sealed record SiteContext(
    WorkspaceAccess Access, Site Site, IReadOnlyList<Site> Sites, IReadOnlyList<Audience> Audiences, TimeZoneInfo Zone, ReportFormat Format)
{
    public SharedView? Share => Access.Share;

    public bool ShowsVisitors => Share is null;

    public string Root => Share is { } share ? Paths.Share(share.Token) : Paths.Overview(Access.Slug, Site.Id);

    public IReadOnlyList<SectionGroup> Groups => Share is { } share ? SharedPages.Groups(share) : SectionGroup.All;

    public string ListPath(ListKind kind) => $"{Root}/lists/{Paths.Code(kind)}";

    public bool Shows(string property) => Share is not { } share || share.Properties.Contains(property);

    public ReportAddress Limit(ReportAddress address)
    {
        if (Share is not { } share)
        {
            return address;
        }

        var released = SharedFields.Of(share);
        var allowsFilters = share.AllowsFilters && released.Count + share.Properties.Count > 0;
        var limited = address with { Released = released, AllowsFilters = allowsFilters, Segment = null, Cohort = null };
        var filters = allowsFilters
            ? address.Filters with
            {
                Fields = [.. address.Filters.Fields.Where(filter => limited.Shows(filter.Field))],
                Properties = [.. address.Filters.Properties.Where(filter => filter.Owner == PropertyOwner.Event && Shows(filter.Key))],
            }
            : FilterSet.None;
        return share.Range is { } range
            ? limited with { Filters = filters, Range = range, Comparison = ComparisonKind.PreviousPeriod }
            : limited with { Filters = filters };
    }

    public Audience? Find(Guid? id, AudienceKind kind) => Audiences.FirstOrDefault(audience => audience.Id == id && audience.Kind == kind);

    public bool Misses(ReportAddress address) =>
        (address.Segment is { } segment && Find(segment, AudienceKind.Segment) is null) || (address.Cohort is { } cohort && Find(cohort, AudienceKind.Cohort) is null);
}
