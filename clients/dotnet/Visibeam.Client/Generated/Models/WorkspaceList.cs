namespace Visibeam.Client;

public sealed record WorkspaceList
{
    public required IReadOnlyList<WorkspaceDetails> Items { get; init; }
}
