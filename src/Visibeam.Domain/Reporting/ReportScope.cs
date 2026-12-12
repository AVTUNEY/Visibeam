namespace Visibeam.Domain.Reporting;

public sealed record ReportScope(Guid SiteId, DateRange Range, string TimeZone, IReadOnlyList<ReportFilter> Filters);
