using Visibeam.Domain.Recording;

namespace Visibeam.Storage.Configuration;

public sealed class SiteRecorder
{
    public Guid SiteId { get; init; }

    public Guid WorkspaceId { get; init; }

    public bool Replay { get; set; }

    public bool Heatmap { get; set; }

    public short ReplayRate { get; set; }

    public short HeatmapRate { get; set; }

    public MaskingLevel Masking { get; set; }

    public int LongestSeconds { get; set; }

    public string LeftOut { get; set; } = "";

    public short KeepDays { get; set; }

    public DateTimeOffset ChangedAt { get; set; }

    public RecorderSettings ToSettings() => new()
    {
        Replay = Replay,
        Heatmap = Heatmap,
        ReplayRate = ReplayRate,
        HeatmapRate = HeatmapRate,
        Masking = Masking,
        LongestSeconds = LongestSeconds,
        LeftOut = LeftOut,
        KeepDays = KeepDays,
    };
}
