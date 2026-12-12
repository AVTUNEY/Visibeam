using Visibeam.Conformance.Comparing;

namespace Visibeam.Conformance.Running;

internal static class FactDump
{
    public const string FolderVariable = "CONFORMANCE_DUMP";

    public static void Write(string caseName, string product, FactSet facts)
    {
        if (Environment.GetEnvironmentVariable(FolderVariable) is not { Length: > 0 } folder)
        {
            return;
        }

        var file = Path.Combine(folder, $"{caseName}.{product}.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllLines(file, facts.Values.OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair => $"{pair.Key}: {pair.Value}"));
    }
}
