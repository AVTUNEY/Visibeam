using System.Globalization;

namespace Visibeam.Conformance.Scenarios;

public sealed class CaseRecording
{
    public const int PageWidth = 1200;
    public const int PageHeight = 3000;
    public const int ViewportHeight = 800;

    public List<string> Clicks { get; set; } = [];

    public List<int> Depths { get; set; } = [];

    public int Seconds { get; set; }

    public IEnumerable<(int X, int Y)> Points => Clicks.Select(static click => click.Split(',')).Select(static parts => (int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture)));
}
