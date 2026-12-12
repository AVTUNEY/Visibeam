namespace Visibeam.Analytics.Querying;

public readonly record struct PageRequest(int Number, int Size)
{
    public int Skip => (Math.Max(1, Number) - 1) * Size;
}
