namespace Visibeam.Conformance.Scenarios;

public static class CaseLoader
{
    public const string SelectionVariable = "CONFORMANCE_CASES";

    private const string CasesFolder = "cases";
    private const string Extension = ".yml";

    private static string Root => Path.Combine(AppContext.BaseDirectory, CasesFolder);

    public static IReadOnlyList<string> Names() =>
    [
        .. Directory.EnumerateFiles(Root, $"*{Extension}", SearchOption.AllDirectories)
            .Select(static file => Path.ChangeExtension(Path.GetRelativePath(Root, file), null).Replace(Path.DirectorySeparatorChar, '/'))
            .Where(IsSelected)
            .Order(StringComparer.Ordinal),
    ];

    public static ConformanceCase Load(string name)
    {
        var loaded = YamlFile.Load<ConformanceCase>(CasesFolder, name + Extension);
        loaded.Name = name;
        return loaded;
    }

    private static bool IsSelected(string name) =>
        Environment.GetEnvironmentVariable(SelectionVariable) is not { Length: > 0 } selection
        || selection.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal));
}
