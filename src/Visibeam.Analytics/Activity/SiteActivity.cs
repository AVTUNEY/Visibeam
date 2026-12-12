namespace Visibeam.Analytics.Activity;

public sealed record SiteActivity(DateTimeOffset? FirstEventAt, DateTimeOffset? LastEventAt, long ActiveVisitors);
