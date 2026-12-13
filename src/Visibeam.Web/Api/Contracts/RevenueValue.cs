namespace Visibeam.Web.Api.Contracts;

internal sealed record RevenueValue(NamedValue Value, string? Country, decimal Amount, long Orders, long Buyers);
