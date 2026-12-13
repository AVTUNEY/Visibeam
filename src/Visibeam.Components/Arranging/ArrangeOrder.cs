using System.Collections.Immutable;

namespace Visibeam.Components.Arranging;

public static class ArrangeOrder
{
    public const int Columns = 12;

    public static ImmutableArray<T> Move<T>(IEnumerable<T> items, Predicate<T> isMoved, int to)
    {
        var order = items.ToImmutableArray();
        var from = order.ToList().FindIndex(isMoved);
        if (from < 0)
        {
            return order;
        }

        var rest = order.RemoveAt(from);
        return rest.Insert(Math.Clamp(to, 0, rest.Length), order[from]);
    }

    public static int Target(IReadOnlyList<int> widths, int from, ArrangeStep step)
    {
        var rows = Rows(widths);
        var row = rows.FindIndex(range => from >= range.First && from < range.First + range.Count);
        return step switch
        {
            ArrangeStep.Earlier => Math.Max(0, from - 1),
            ArrangeStep.Later => Math.Min(widths.Count - 1, from + 1),
            ArrangeStep.First => 0,
            ArrangeStep.Last => widths.Count - 1,
            ArrangeStep.RowAbove => row == 0 ? from : Math.Min(rows[row - 1].First + from - rows[row].First, rows[row].First - 1),
            ArrangeStep.RowBelow => row == rows.Count - 1 ? from : Math.Min(rows[row + 1].First + from - rows[row].First, rows[row + 1].First + rows[row + 1].Count - 1),
            _ => from,
        };
    }

    private static List<(int First, int Count)> Rows(IReadOnlyList<int> widths)
    {
        List<(int First, int Count)> rows = [];
        var left = 0;
        for (var index = 0; index < widths.Count; index++)
        {
            if (widths[index] > left)
            {
                rows.Add((index, 0));
                left = Columns;
            }

            left -= widths[index];
            rows[^1] = (rows[^1].First, rows[^1].Count + 1);
        }

        return rows;
    }
}
