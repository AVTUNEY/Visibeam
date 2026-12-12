namespace Visibeam.Web.Features.Revenue;

internal sealed record RevenueReadout(string Label, string Value, double? Change, string? Before, RevenueFigure? Shows = null);
