namespace Visibeam.Ingestion.Recording;

public sealed record InteractionBatch
{
    public string? Pass { get; init; }

    public double Now { get; init; }

    public InteractionPayload[]? Items { get; init; }
}
