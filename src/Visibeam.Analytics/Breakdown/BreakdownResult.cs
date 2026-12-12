namespace Visibeam.Analytics.Breakdown;

public sealed record BreakdownResult(IReadOnlyList<BreakdownRow> Rows, long Size);
