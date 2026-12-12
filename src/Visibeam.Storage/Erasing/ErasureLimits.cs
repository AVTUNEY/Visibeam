namespace Visibeam.Storage.Erasing;

public sealed record ErasureLimits(int RowsPerPiece, int SessionsPerPiece)
{
    public static ErasureLimits Standard { get; } = new(5_000, 500);
}
