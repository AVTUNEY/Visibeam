namespace Visibeam.Client;

public sealed record KeyDetails
{
    public required string Person { get; init; }

    public required Guid? PersonId { get; init; }

    public required string KeyName { get; init; }

    public required bool MayChange { get; init; }

    public required IReadOnlyList<WorkspaceDetails> Workspaces { get; init; }
}
