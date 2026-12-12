namespace Visibeam.Conformance.Products;

public interface IProduct : IAsyncDisposable
{
    string Name { get; }

    Task StartAsync(CancellationToken cancellationToken);

    Task<ISite> CreateSiteAsync(string name, bool carriesToken, CancellationToken cancellationToken);
}
