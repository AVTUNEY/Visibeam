namespace Visibeam.Analytics.Revenue;

public sealed record RevenueEvent(string Name, decimal Sum, long Orders);
