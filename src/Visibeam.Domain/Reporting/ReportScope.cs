namespace Visibeam.Domain.Reporting;

public sealed record ReportScope(Guid SiteId, DateRange Range, string TimeZone, FilterSet Filters);
