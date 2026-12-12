namespace Visibeam.Ingestion.Sites;

public interface ISiteSource
{
    Task<IReadOnlyList<CollectedSite>> LoadAsync(CancellationToken cancellationToken);
}
