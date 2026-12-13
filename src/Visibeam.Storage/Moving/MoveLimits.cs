namespace Visibeam.Storage.Moving;

public sealed record MoveLimits(int RowsPerPiece, int SessionsPerPiece)
{
    public static MoveLimits Standard { get; } = new(5_000, 500);
}
