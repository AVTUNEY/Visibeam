using Visibeam.Components.Formatting;
using Visibeam.Domain.Audiences;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Features.Reports;

public sealed record SiteContext(
    WorkspaceAccess Access, Site Site, IReadOnlyList<Site> Sites, IReadOnlyList<Audience> Audiences, TimeZoneInfo Zone, ReportFormat Format)
{
    public Audience? Find(Guid? id, AudienceKind kind) => Audiences.FirstOrDefault(audience => audience.Id == id && audience.Kind == kind);

    public bool Misses(ReportAddress address) =>
        (address.Segment is { } segment && Find(segment, AudienceKind.Segment) is null) || (address.Cohort is { } cohort && Find(cohort, AudienceKind.Cohort) is null);
}
