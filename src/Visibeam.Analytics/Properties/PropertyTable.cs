namespace Visibeam.Analytics.Properties;

public sealed record PropertyTable(IReadOnlyList<PropertyTableRow> Rows, long Total);
