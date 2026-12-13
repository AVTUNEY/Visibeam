using Visibeam.Domain.Sites;

namespace Visibeam.Conformance.Products;

public interface IProduct : IAsyncDisposable
{
    string Name { get; }

    Task StartAsync(CancellationToken cancellationToken);

    Task<ISite> CreateSiteAsync(string name, SiteKind kind, bool carriesToken, CancellationToken cancellationToken);
}
