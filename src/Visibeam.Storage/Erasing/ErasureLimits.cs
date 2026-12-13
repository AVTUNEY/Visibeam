namespace Visibeam.Storage.Erasing;

public sealed record ErasureLimits(int RowsPerPiece, int SessionsPerPiece, int RecordingsPerPiece = 20)
{
    public static ErasureLimits Standard { get; } = new(5_000, 500);
}
