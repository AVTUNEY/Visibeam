namespace Visibeam.Storage.Configuration;

public sealed class PasswordLink
{
    public Guid Id { get; init; }

    public Guid PersonId { get; init; }

    public required byte[] TokenHash { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }
}
