namespace Visibeam.Load.Measuring;

internal sealed record LatencySummary(int Count, double P50, double P95, double P99, double Highest);
