namespace Visibeam.Analytics.Querying;

public readonly record struct PageRequest(int Number, int Size)
{
    public int Skip => (Math.Max(1, Number) - 1) * Size;

    public PageRequest Within(long total) => this with { Number = (int)Math.Clamp(Number, 1, Math.Max(1, (total + Size - 1) / Size)) };
}
