namespace Visibeam.Domain.Reporting;

public sealed record ReportFilter(FilterField Field, FilterOperator Operator, IReadOnlyList<string> Values);
