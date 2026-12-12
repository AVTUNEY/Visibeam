using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Properties;

public sealed record DateDistribution(
    long Count, DateTimeOffset? Earliest, DateTimeOffset? Latest, BucketUnit Unit, IReadOnlyList<PropertySeriesPoint> Points);
