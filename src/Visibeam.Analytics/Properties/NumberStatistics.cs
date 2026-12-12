namespace Visibeam.Analytics.Properties;

public sealed record NumberStatistics(long Count, double? Minimum, double? Average, double? Median, double? Maximum, double? Sum, double? Percentile95);
