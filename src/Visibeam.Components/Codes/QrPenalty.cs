namespace Visibeam.Components.Codes;

internal static class QrPenalty
{
    private static readonly bool[] _finder = [true, false, true, true, true, false, true, false, false, false, false];

    public static int Of(bool[,] grid)
    {
        var size = grid.GetLength(0);
        var lines = Enumerable.Range(0, size)
            .SelectMany(index => new[] { Line(size, column => grid[index, column]), Line(size, row => grid[row, index]) });
        return lines.Sum(static line => Runs(line) + Finders(line)) + Squares(grid, size) + Balance(grid, size);
    }

    private static bool[] Line(int size, Func<int, bool> read) => [.. Enumerable.Range(0, size).Select(read)];

    private static int Runs(bool[] line)
    {
        var penalty = 0;
        var length = 1;
        for (var index = 1; index <= line.Length; index++)
        {
            if (index < line.Length && line[index] == line[index - 1])
            {
                length++;
                continue;
            }

            penalty += length >= 5 ? length - 2 : 0;
            length = 1;
        }

        return penalty;
    }

    private static int Finders(bool[] line)
    {
        var found = 0;
        for (var start = 0; start + _finder.Length <= line.Length; start++)
        {
            var part = line.AsSpan(start, _finder.Length);
            found += part.SequenceEqual(_finder) ? 1 : 0;
            found += IsReversed(part) ? 1 : 0;
        }

        return found * 40;
    }

    private static bool IsReversed(ReadOnlySpan<bool> part)
    {
        for (var index = 0; index < part.Length; index++)
        {
            if (part[index] != _finder[^(index + 1)])
            {
                return false;
            }
        }

        return true;
    }

    private static int Squares(bool[,] grid, int size)
    {
        var penalty = 0;
        for (var row = 1; row < size; row++)
        {
            for (var column = 1; column < size; column++)
            {
                var isDark = grid[row, column];
                penalty += grid[row - 1, column] == isDark && grid[row, column - 1] == isDark && grid[row - 1, column - 1] == isDark ? 3 : 0;
            }
        }

        return penalty;
    }

    private static int Balance(bool[,] grid, int size)
    {
        var dark = grid.Cast<bool>().Count(static isDark => isDark);
        return (int)(Math.Abs((dark * 100.0 / (size * size)) - 50) / 5) * 10;
    }
}
