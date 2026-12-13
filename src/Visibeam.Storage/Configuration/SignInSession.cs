namespace Visibeam.Storage.Configuration;

public sealed class SignInSession
{
    public Guid Id { get; init; }

    public Guid PersonId { get; init; }

    public required byte[] TokenHash { get; init; }

    public string? Browser { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset LastSeenAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
