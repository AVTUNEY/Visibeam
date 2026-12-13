using System.Globalization;

namespace Visibeam.Domain.Recording;

public sealed record RecorderSettings
{
    private const char CodeSeparator = '|';
    private const int CodeParts = 6;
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

    public string Code => string.Join(
        CodeSeparator,
        (Replay ? ReplayRate : 0).ToString(CultureInfo.InvariantCulture),
        (Heatmap ? HeatmapRate : 0).ToString(CultureInfo.InvariantCulture),
        Masking.ToString(),
        LongestSeconds.ToString(CultureInfo.InvariantCulture),
        KeepDays.ToString(CultureInfo.InvariantCulture),
        LeftOut);

    public static RecorderSettings? Parse(string? code)
    {
        var parts = code?.Split(CodeSeparator, CodeParts);
        return parts is { Length: CodeParts } && int.TryParse(parts[0], CultureInfo.InvariantCulture, out var replay)
            && int.TryParse(parts[1], CultureInfo.InvariantCulture, out var heatmap) && Enum.TryParse<MaskingLevel>(parts[2], out var masking)
            && int.TryParse(parts[3], CultureInfo.InvariantCulture, out var longest) && int.TryParse(parts[4], CultureInfo.InvariantCulture, out var days)
            ? new()
            {
                Replay = replay > 0,
                Heatmap = heatmap > 0,
                ReplayRate = replay,
                HeatmapRate = heatmap,
                Masking = masking,
                LongestSeconds = longest,
                KeepDays = days,
                LeftOut = parts[5],
            }
            : null;
    }
}
