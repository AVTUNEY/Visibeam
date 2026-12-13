namespace Visibeam.Ingestion.Recording;

public sealed record ContentHeader
{
    public string? Pass { get; init; }

    public int Number { get; init; }

    public double Now { get; init; }

    public bool Packed { get; init; }

    public int ViewportWidth { get; init; }

    public int PageWidth { get; init; }

    public int PageHeight { get; init; }
}
