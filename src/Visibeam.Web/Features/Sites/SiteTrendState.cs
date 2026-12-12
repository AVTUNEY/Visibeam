using Visibeam.Analytics.Sites;

namespace Visibeam.Web.Features.Sites;

public sealed record SiteTrendState(string Slug, Dictionary<Guid, SiteTrend>? Trends);
