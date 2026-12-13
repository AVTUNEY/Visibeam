using System.Text;

namespace Visibeam.Components.Codes;

public static class QrCode
{
    private const int Masks = 8;

    public static int LongestText { get; } = QrVersion.All[^1].LongestText;

    public static bool[,] Create(string text)
    {
        var length = Encoding.UTF8.GetByteCount(text);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, LongestText, nameof(text));
        var version = QrVersion.All.First(version => length <= version.LongestText);
        var grid = new QrGrid(version, QrData.Codewords(text, version));
        return Enumerable.Range(0, Masks).Select(grid.WithMask).MinBy(QrPenalty.Of)!;
    }
}
