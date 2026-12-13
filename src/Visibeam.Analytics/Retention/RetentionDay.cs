namespace Visibeam.Analytics.Retention;

public sealed record RetentionDay(DateOnly Day, long Visitors, IReadOnlyDictionary<int, long> Returned);
