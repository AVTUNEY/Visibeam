namespace Visibeam.Components.Codes;

internal sealed record QrVersion(int Number, int CorrectionPerBlock, int Blocks)
{
    private static readonly int[] _corrections = [10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26];
    private static readonly int[] _blocks = [1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16];

    public static IReadOnlyList<QrVersion> All { get; } =
        [.. _corrections.Select(static (correction, index) => new QrVersion(index + 1, correction, _blocks[index]))];

    public int Size => (4 * Number) + 17;

    public int Codewords => Modules / 8;

    public int DataCodewords => Codewords - (CorrectionPerBlock * Blocks);

    public int LengthBits => Number < 10 ? 8 : 16;

    public int LongestText => ((DataCodewords * 8) - 4 - LengthBits) / 8;

    public IReadOnlyList<int> AlignmentCentres
    {
        get
        {
            if (Number == 1)
            {
                return [];
            }

            var count = (Number / 7) + 2;
            var step = ((Number * 8) + (count * 3) + 5) / ((count * 4) - 4) * 2;
            return [6, .. Enumerable.Range(0, count - 1).Select(index => Size - 7 - (index * step)).Reverse()];
        }
    }

    private int Modules
    {
        get
        {
            var modules = (((16 * Number) + 128) * Number) + 64;
            if (Number >= 2)
            {
                var alignments = (Number / 7) + 2;
                modules -= (((25 * alignments) - 10) * alignments) - 55;
            }

            return Number >= 7 ? modules - 36 : modules;
        }
    }
}
