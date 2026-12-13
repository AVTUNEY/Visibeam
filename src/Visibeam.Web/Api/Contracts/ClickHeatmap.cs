using Visibeam.Analytics.Recording;
using Visibeam.Domain.Recording;

namespace Visibeam.Web.Api.Contracts;

internal sealed record ClickHeatmap(
    Period Period,
    string Path,
    WidthClass Width,
    IReadOnlyList<WidthCount> Widths,
    long Clicks,
    long Visits,
    IReadOnlyList<HeatSpot> Spots,
    IReadOnlyList<ClickedElement> Elements);
