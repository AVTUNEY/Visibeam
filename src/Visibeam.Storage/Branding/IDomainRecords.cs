namespace Visibeam.Storage.Branding;

public interface IDomainRecords
{
    Task<IReadOnlyList<string>?> TextAsync(string name, CancellationToken cancellationToken);
}
