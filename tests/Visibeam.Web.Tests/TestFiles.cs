namespace Visibeam.Web.Tests;

internal static class TestFiles
{
    private const string Solution = "Visibeam.slnx";

    public static string Root { get; } = Find(new(AppContext.BaseDirectory));

    private static string Find(DirectoryInfo folder) =>
        File.Exists(Path.Combine(folder.FullName, Solution)) ? folder.FullName : Find(folder.Parent ?? throw new InvalidOperationException($"{Solution} not found."));
}
