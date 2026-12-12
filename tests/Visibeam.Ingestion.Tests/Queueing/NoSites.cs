using Visibeam.Ingestion.Sites;

namespace Visibeam.Ingestion.Tests.Queueing;

internal sealed class NoSites : ISiteSource
{
    public Task<IReadOnlyList<CollectedSite>> LoadAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<CollectedSite>>([]);
}
