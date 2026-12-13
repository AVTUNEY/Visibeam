using Visibeam.Analytics.Recording;
using Visibeam.Domain.Recording;

namespace Visibeam.Web.Features.Heatmaps;

public sealed record HeatmapsData
{
    public HeatPageList? Pages { get; init; }

    public RecorderSettings? Recorder { get; init; }

    public string? Path { get; init; }

    public WidthClass Width { get; init; } = WidthClass.Wide;

    public IReadOnlyList<WidthCount>? Widths { get; init; }

    public ClickHeat? Clicks { get; init; }

    public ScrollHeat? Scroll { get; init; }

    public PageSnapshot? Snapshot { get; init; }
}
