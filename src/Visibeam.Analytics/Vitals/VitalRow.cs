namespace Visibeam.Analytics.Vitals;

public sealed record VitalRow(string Value, VitalSpread Spread, string? Country = null);
