namespace Visibeam.Storage.Configuration;

public sealed class BackupCode
{
    public Guid PersonId { get; init; }

    public required byte[] CodeHash { get; init; }
}
