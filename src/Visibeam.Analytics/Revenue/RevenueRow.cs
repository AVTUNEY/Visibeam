namespace Visibeam.Analytics.Revenue;

public sealed record RevenueRow(string Value, string? Country, decimal Sum, long Orders, long Buyers);
