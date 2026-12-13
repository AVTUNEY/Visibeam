using Visibeam.Analytics.Recording;
using Visibeam.Domain.Recording;

namespace Visibeam.Web.Api.Contracts;

internal sealed record ScrollHeatmap(
    Period Period, string Path, WidthClass Width, IReadOnlyList<WidthCount> Widths, long Visits, double? TypicalDepth, IReadOnlyList<ScrollStep> Steps);
