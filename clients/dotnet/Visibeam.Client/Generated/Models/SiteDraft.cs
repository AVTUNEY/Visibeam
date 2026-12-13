namespace Visibeam.Client;

public sealed record SiteDraft
{
    public required string Name { get; init; }

    public required string Domain { get; init; }
}
