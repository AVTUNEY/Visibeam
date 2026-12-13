namespace Visibeam.Domain.Recording;

public sealed record RecorderSettings
{
    private const int UsualRate = 15;
    private const int UsualLength = 600;
    private const int UsualDays = 30;

    public static RecorderSettings Off { get; } = new();

    public bool Replay { get; init; }

    public bool Heatmap { get; init; }

    public int ReplayRate { get; init; } = UsualRate;

    public int HeatmapRate { get; init; } = UsualRate;

    public MaskingLevel Masking { get; init; } = MaskingLevel.Strict;

    public int LongestSeconds { get; init; } = UsualLength;

    public string LeftOut { get; init; } = "";

    public int KeepDays { get; init; } = UsualDays;

    public bool IsOn => Replay || Heatmap;
}
