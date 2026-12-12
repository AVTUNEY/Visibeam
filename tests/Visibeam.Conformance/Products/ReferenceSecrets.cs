namespace Visibeam.Conformance.Products;

internal static class ReferenceSecrets
{
    private const string SettingsFile = ".local/reference.env";
    private const string SolutionFile = "Visibeam.slnx";

    private static readonly Lazy<Dictionary<string, string>> _settings = new(Load);

    public static string Password => Read("REFERENCE_PASSWORD");

    public static string CacheHeader => Read("REFERENCE_CACHE_HEADER");

    private static string Read(string name) =>
        Environment.GetEnvironmentVariable(name) ?? _settings.Value.GetValueOrDefault(name)
        ?? throw new InvalidOperationException($"{name} is missing. Set it in the environment or in {SettingsFile}.");

    private static Dictionary<string, string> Load()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFile)))
        {
            directory = directory.Parent;
        }

        var file = Path.Combine(directory?.FullName ?? "", SettingsFile);
        return File.Exists(file)
            ? File.ReadAllLines(file).Select(static line => line.Split('=', 2)).Where(static parts => parts.Length == 2)
                .ToDictionary(static parts => parts[0], static parts => parts[1], StringComparer.Ordinal)
            : [];
    }
}
