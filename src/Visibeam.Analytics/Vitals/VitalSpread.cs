namespace Visibeam.Analytics.Vitals;

public sealed record VitalSpread(double? Median, double? Typical, double? Slowest, long Measured);
