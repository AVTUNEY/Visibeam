namespace Visibeam.Architecture.Tests;

internal static class RepositoryLayout
{
    private const string SolutionFile = "Visibeam.slnx";

    private static readonly string[] _sourceFolders = ["src", "clients", "tests", "tools"];

    private static readonly string[] _generatedFolders = ["bin", "obj", "node_modules", "dist", "artifacts"];

    public static string Root { get; } = FindRoot();

    public static string Src => Path.Combine(Root, "src");

    public static IEnumerable<string> FilesWithExtension(params string[] extensions) =>
        _sourceFolders
            .Select(static folder => Path.Combine(Root, folder))
            .Where(Directory.Exists)
            .SelectMany(static folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            .Where(file => extensions.Contains(Path.GetExtension(file), StringComparer.Ordinal))
            .Where(static file => !IsGenerated(file));

    public static string Relative(string path) => Path.GetRelativePath(Root, path);

    private static bool IsGenerated(string file) =>
        Relative(file).Split(Path.DirectorySeparatorChar).Any(static part => _generatedFolders.Contains(part, StringComparer.Ordinal));

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFile)))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException($"{SolutionFile} not found above {AppContext.BaseDirectory}.");
    }
}
