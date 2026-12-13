namespace Visibeam.Ingestion.Recording;

public sealed record InteractionPayload
{
    public int Number { get; init; }

    public double At { get; init; }

    public int ViewportWidth { get; init; }

    public int PageWidth { get; init; }

    public int PageHeight { get; init; }

    public int? X { get; init; }

    public int? Y { get; init; }

    public int? Depth { get; init; }

    public string? Element { get; init; }
}
