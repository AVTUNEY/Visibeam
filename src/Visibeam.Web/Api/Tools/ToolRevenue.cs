using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Tools;

internal sealed record ToolRevenue(RevenueAnswer Totals, IReadOnlyList<RevenueValue>? Rows);
