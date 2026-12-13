namespace Visibeam.Client;

public sealed record BoardItem
{
    public Guid? Id { get; init; }

    public required string Kind { get; init; }

    public Guid? SiteId { get; init; }

    public string? Title { get; init; }

    public string? Width { get; init; }

    public string? Height { get; init; }

    public string? Figure { get; init; }

    public string? Field { get; init; }

    public Guid? ReportId { get; init; }

    public string? Event { get; init; }

    public string? Property { get; init; }

    public string? PropertyKind { get; init; }

    public string? Vital { get; init; }

    public string? Currency { get; init; }

    public string? Words { get; init; }
}
