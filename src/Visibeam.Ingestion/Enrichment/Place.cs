namespace Visibeam.Ingestion.Enrichment;

public sealed record Place(string? Country, string? Region, string? City)
{
    public static Place Unknown { get; } = new(null, null, null);
}
