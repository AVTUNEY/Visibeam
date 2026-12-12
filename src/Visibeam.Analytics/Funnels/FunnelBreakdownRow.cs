namespace Visibeam.Analytics.Funnels;

public sealed record FunnelBreakdownRow(string Value, IReadOnlyList<long> Visitors);
