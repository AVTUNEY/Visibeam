namespace Visibeam.Components.Codes;

internal sealed class QrGrid
{
    private const int FormatMask = 0x5412;
    private const int FormatDivisor = 0x537;
    private const int VersionDivisor = 0x1F25;
    private const int TimingLine = 6;

    private readonly QrVersion _version;
    private readonly bool[,] _dark;
    private readonly bool[,] _fixed;

    public QrGrid(QrVersion version, byte[] codewords)
    {
        _version = version;
        _dark = new bool[version.Size, version.Size];
        _fixed = new bool[version.Size, version.Size];
        DrawPatterns();
        DrawCodewords(codewords);
    }

    private int Size => _version.Size;

    public bool[,] WithMask(int mask)
    {
        var result = (bool[,])_dark.Clone();
        for (var row = 0; row < Size; row++)
        {
            for (var column = 0; column < Size; column++)
            {
                result[row, column] ^= !_fixed[row, column] && IsMasked(mask, row, column);
            }
        }

        DrawFormat(result, mask);
        return result;
    }

    private static bool IsMasked(int mask, int row, int column) => mask switch
    {
        0 => (row + column) % 2 == 0,
        1 => row % 2 == 0,
        2 => column % 3 == 0,
        3 => (row + column) % 3 == 0,
        4 => ((row / 2) + (column / 3)) % 2 == 0,
        5 => (row * column % 2) + (row * column % 3) == 0,
        6 => ((row * column % 2) + (row * column % 3)) % 2 == 0,
        _ => (((row + column) % 2) + (row * column % 3)) % 2 == 0,
    };

    private static int WithRemainder(int value, int divisor, int bits)
    {
        var remainder = value;
        for (var round = 0; round < bits; round++)
        {
            remainder = (remainder << 1) ^ ((remainder >> (bits - 1)) * divisor);
        }

        return (value << bits) | remainder;
    }

    private void DrawPatterns()
    {
        for (var index = 0; index < Size; index++)
        {
            Fix(TimingLine, index, index % 2 == 0);
            Fix(index, TimingLine, index % 2 == 0);
        }

        DrawFinder(3, 3);
        DrawFinder(3, Size - 4);
        DrawFinder(Size - 4, 3);
        var centres = _version.AlignmentCentres;
        foreach (var row in centres)
        {
            foreach (var column in centres.Where(column => !IsCorner(centres, row, column)))
            {
                DrawAlignment(row, column);
            }
        }

        foreach (var (row, column, _) in FormatPlaces())
        {
            Fix(row, column, false);
        }

        Fix(Size - 8, 8, true);
        DrawVersion();
    }

    private static bool IsCorner(IReadOnlyList<int> centres, int row, int column) =>
        (row == centres[0] && (column == centres[0] || column == centres[^1])) || (row == centres[^1] && column == centres[0]);

    private void DrawFinder(int centreRow, int centreColumn)
    {
        for (var row = Math.Max(0, centreRow - 4); row <= Math.Min(Size - 1, centreRow + 4); row++)
        {
            for (var column = Math.Max(0, centreColumn - 4); column <= Math.Min(Size - 1, centreColumn + 4); column++)
            {
                var distance = Math.Max(Math.Abs(row - centreRow), Math.Abs(column - centreColumn));
                Fix(row, column, distance is not (2 or 4));
            }
        }
    }

    private void DrawAlignment(int centreRow, int centreColumn)
    {
        for (var row = -2; row <= 2; row++)
        {
            for (var column = -2; column <= 2; column++)
            {
                Fix(centreRow + row, centreColumn + column, Math.Max(Math.Abs(row), Math.Abs(column)) != 1);
            }
        }
    }

    private void DrawVersion()
    {
        if (_version.Number < 7)
        {
            return;
        }

        var bits = WithRemainder(_version.Number, VersionDivisor, 12);
        for (var index = 0; index < 18; index++)
        {
            var isDark = ((bits >> index) & 1) == 1;
            Fix(index / 3, Size - 11 + (index % 3), isDark);
            Fix(Size - 11 + (index % 3), index / 3, isDark);
        }
    }

    private void DrawFormat(bool[,] result, int mask)
    {
        var bits = WithRemainder(mask, FormatDivisor, 10) ^ FormatMask;
        foreach (var (row, column, bit) in FormatPlaces())
        {
            result[row, column] = ((bits >> bit) & 1) == 1;
        }
    }

    private IEnumerable<(int Row, int Column, int Bit)> FormatPlaces()
    {
        for (var bit = 0; bit < 15; bit++)
        {
            yield return bit switch
            {
                < 6 => (bit, 8, bit),
                6 => (7, 8, bit),
                7 => (8, 8, bit),
                8 => (8, 7, bit),
                _ => (8, 14 - bit, bit),
            };
            yield return bit < 8 ? (8, Size - 1 - bit, bit) : (Size - 15 + bit, 8, bit);
        }
    }

    private void DrawCodewords(byte[] codewords)
    {
        var position = 0;
        for (var right = Size - 1; right >= 1; right -= 2)
        {
            right = right == TimingLine ? TimingLine - 1 : right;
            for (var step = 0; step < Size; step++)
            {
                var row = ((right + 1) & 2) == 0 ? Size - 1 - step : step;
                foreach (var column in new[] { right, right - 1 }.Where(column => !_fixed[row, column] && position < codewords.Length * 8))
                {
                    _dark[row, column] = ((codewords[position / 8] >> (7 - (position % 8))) & 1) == 1;
                    position++;
                }
            }
        }
    }

    private void Fix(int row, int column, bool isDark)
    {
        _dark[row, column] = isDark;
        _fixed[row, column] = true;
    }
}
