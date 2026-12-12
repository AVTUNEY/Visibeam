namespace Visibeam.Ingestion.Events;

public sealed record VisitorDetails
{
    public string? Browser { get; init; }

    public string? OperatingSystem { get; init; }

    public string? Device { get; init; }

    public string? Screen { get; init; }

    public string? Language { get; init; }

    public string? Country { get; init; }

    public string? Region { get; init; }

    public string? City { get; init; }
}
