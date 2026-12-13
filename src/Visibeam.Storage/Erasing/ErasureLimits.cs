namespace Visibeam.Storage.Erasing;

public sealed record ErasureLimits(int RowsPerPiece, int SessionsPerPiece, int RecordingsPerPiece)
{
    public static ErasureLimits Standard { get; } = new(5_000, 500, 20);
}
