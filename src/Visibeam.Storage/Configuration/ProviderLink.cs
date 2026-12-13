namespace Visibeam.Storage.Configuration;

public sealed class ProviderLink
{
    public required string Issuer { get; init; }

    public required string Subject { get; init; }

    public Guid PersonId { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
