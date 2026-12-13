namespace Visibeam.Analytics.Revenue;

public sealed record RevenuePoint(DateTimeOffset At, decimal Sum, long Orders);
