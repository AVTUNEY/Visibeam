namespace Visibeam.Web.Api.Contracts;

internal sealed record RevenueSeriesPoint(DateTimeOffset At, decimal Amount, long Orders);
