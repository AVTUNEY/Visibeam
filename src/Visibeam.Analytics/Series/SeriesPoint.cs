namespace Visibeam.Analytics.Series;

public sealed record SeriesPoint(DateTimeOffset At, long Visitors, long Views);
