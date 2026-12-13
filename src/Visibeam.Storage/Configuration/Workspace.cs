namespace Visibeam.Storage.Configuration;

public sealed class Workspace
{
    public Guid Id { get; init; }

    public required string Name { get; set; }

    public required string Slug { get; set; }

    public bool RequiresSecondFactor { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? DeletedAt { get; set; }
}
