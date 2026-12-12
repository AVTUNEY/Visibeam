namespace Visibeam.Analytics.Errors;

public sealed record ErrorPoint(DateTimeOffset At, long Occurrences, long Visits);
