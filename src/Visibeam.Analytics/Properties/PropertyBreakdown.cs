namespace Visibeam.Analytics.Properties;

public sealed record PropertyBreakdown(IReadOnlyList<PropertyValueRow> Rows, long Total, long DistinctValues);
