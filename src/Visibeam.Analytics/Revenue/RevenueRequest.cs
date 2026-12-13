namespace Visibeam.Analytics.Revenue;

public sealed record RevenueRequest(string Currency, string? Event = null);
