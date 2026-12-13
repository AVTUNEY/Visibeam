using System.Globalization;
using Visibeam.Domain.Recording;

namespace Visibeam.Web.Features.Sites;

public sealed class RecorderForm
{
    public bool Replay { get; set; }

    public bool Heatmap { get; set; }

    public string ReplayRate { get; set; } = "";

    public string HeatmapRate { get; set; } = "";

    public bool IsModerate { get; set; }

    public string Longest { get; set; } = "";

    public string LeftOut { get; set; } = "";

    public string KeepDays { get; set; } = "";

    public static RecorderForm Of(RecorderSettings settings) => new()
    {
        Replay = settings.Replay,
        Heatmap = settings.Heatmap,
        ReplayRate = Written(settings.ReplayRate),
        HeatmapRate = Written(settings.HeatmapRate),
        IsModerate = settings.Masking == MaskingLevel.Moderate,
        Longest = Written(settings.LongestSeconds),
        LeftOut = settings.LeftOut.Replace(", ", "\n", StringComparison.Ordinal),
        KeepDays = Written(settings.KeepDays),
    };

    public RecorderSettings ToSettings() => new()
    {
        Replay = Replay,
        Heatmap = Heatmap,
        ReplayRate = Number(ReplayRate),
        HeatmapRate = Number(HeatmapRate),
        Masking = IsModerate ? MaskingLevel.Moderate : MaskingLevel.Strict,
        LongestSeconds = Number(Longest),
        LeftOut = LeftOut,
        KeepDays = Number(KeepDays),
    };

    private static string Written(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static int Number(string typed) => int.TryParse(typed, CultureInfo.InvariantCulture, out var number) ? number : 0;
}
