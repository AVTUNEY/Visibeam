namespace Visibeam.Web.Api.Contracts;

internal sealed record SiteVisitors(Guid SiteId, long Visitors, IReadOnlyList<long> HalfDays);
