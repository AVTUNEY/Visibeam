namespace Visibeam.Architecture.Tests;

internal static class AllowedDependencies
{
    private const string Domain = "Visibeam.Domain";
    private const string Ingestion = "Visibeam.Ingestion";
    private const string Storage = "Visibeam.Storage";
    private const string Analytics = "Visibeam.Analytics";
    private const string Components = "Visibeam.Components";
    private const string Collector = "Visibeam.Collector";
    private const string Web = "Visibeam.Web";

    private static readonly Dictionary<string, string[]> _rules = new(StringComparer.Ordinal)
    {
        [Domain] = [],
        [Ingestion] = [Domain],
        [Storage] = [Domain, Ingestion],
        [Analytics] = [Domain, Storage],
        [Components] = [Domain],
        [Collector] = [Domain, Ingestion, Storage],
        [Web] = [Domain, Storage, Analytics, Components],
    };

    public static IReadOnlyCollection<string> WithoutAspNetCore { get; } = [Domain, Ingestion, Storage, Analytics];

    public static bool IsKnown(string project) => _rules.ContainsKey(project);

    public static bool Allows(string project, string reference) =>
        _rules.TryGetValue(project, out var allowed) && allowed.Contains(reference, StringComparer.Ordinal);
}
