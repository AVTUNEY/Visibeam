using System.Collections.Concurrent;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Products;
using Visibeam.Conformance.Running;
using Visibeam.Conformance.Scenarios;
using Visibeam.Testing;

namespace Visibeam.Conformance;

public sealed class ConformanceEnvironment : IAsyncLifetime
{
    private readonly TestDatabase _database = new();
    private readonly ScenarioBuilder _scenarios = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly ConcurrentDictionary<string, Lazy<CaseRun>> _runs = new(StringComparer.Ordinal);
    private readonly ReferenceProduct _reference;
    private readonly ReferenceProduct _twin;
    private readonly VisibeamProduct _visibeam;

    public ConformanceEnvironment()
    {
        var rules = ApiRules.Load();
        var labels = new BucketLabels(rules.Buckets);
        var reports = new ReferenceReports(rules, new(), labels);
        _reference = new("reference", _database, reports);
        _twin = new("twin", _database, reports);
        _visibeam = new(_database, labels);
    }

    public async ValueTask InitializeAsync()
    {
        await _database.InitializeAsync();
        await Task.WhenAll(_reference.StartAsync(_stopping.Token), _twin.StartAsync(_stopping.Token), _visibeam.StartAsync(_stopping.Token));
    }

    public CaseRun Run(ConformanceCase source) => _runs.GetOrAdd(source.Name, _ => new(() => Start(source))).Value;

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        await _reference.DisposeAsync();
        await _twin.DisposeAsync();
        await _visibeam.DisposeAsync();
        await _database.DisposeAsync();
        _stopping.Dispose();
    }

    private CaseRun Start(ConformanceCase source)
    {
        var scenario = _scenarios.Build(source, TimeProvider.System.GetUtcNow());
        return new(Run(_reference), Run(_twin), Run(_visibeam));

        Task<FactSet> Run(IProduct product) => CaseRunner.RunAsync(product, source.Name, scenario, _stopping.Token);
    }
}
