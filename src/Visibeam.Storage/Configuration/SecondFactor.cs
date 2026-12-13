namespace Visibeam.Storage.Configuration;

public sealed class SecondFactor
{
    public Guid PersonId { get; init; }

    public required string ProtectedKey { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ConfirmedAt { get; set; }

    public long LastStep { get; set; }

    public int Failures { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }
}
