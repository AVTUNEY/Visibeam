using System.Reflection;

namespace Visibeam.Storage.Migrations;

internal sealed record MigrationScript(string Name, string Sql)
{
    private const string ResourcePrefix = "Visibeam.Storage.Migrations.Scripts.";

    public static IReadOnlyList<MigrationScript> All()
    {
        var assembly = Assembly.GetExecutingAssembly();
        return
        [
            .. assembly.GetManifestResourceNames()
                .Where(static name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
                .Select(name => new MigrationScript(name[ResourcePrefix.Length..], Read(assembly, name))),
        ];
    }

    private static string Read(Assembly assembly, string resource)
    {
        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
        return reader.ReadToEnd();
    }
}
