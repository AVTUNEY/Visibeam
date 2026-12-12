namespace Visibeam.Analytics.Sites;

public sealed record SiteTrend(long Visitors, IReadOnlyList<long> HalfDays);
