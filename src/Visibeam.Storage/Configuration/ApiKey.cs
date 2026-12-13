namespace Visibeam.Storage.Configuration;

public sealed class ApiKey
{
    public Guid Id { get; init; }

    public Guid PersonId { get; init; }

    public required string Name { get; init; }

    public required byte[] KeyHash { get; init; }

    public required string Hint { get; init; }

    public bool MayChange { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ExpiresAt { get; init; }

    public DateTimeOffset? LastUsedAt { get; init; }
}
