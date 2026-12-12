namespace Visibeam.Analytics.Events;

public sealed record EventSeriesPoint(DateTimeOffset At, long Events, long Visitors);
