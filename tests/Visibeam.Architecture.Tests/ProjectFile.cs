using System.Xml.Linq;

namespace Visibeam.Architecture.Tests;

internal sealed record ProjectFile(string Name, IReadOnlyList<string> References, bool UsesAspNetCore)
{
    private const string AspNetCoreFramework = "Microsoft.AspNetCore.App";
    private const string WebSdk = "Microsoft.NET.Sdk.Web";

    public static IReadOnlyList<ProjectFile> AllUnder(string root) =>
        [.. Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories).Select(Load)];

    private static ProjectFile Load(string path)
    {
        var document = XDocument.Load(path);
        var references = Includes(document, "ProjectReference").Select(static include => Path.GetFileNameWithoutExtension(include));
        var usesAspNetCore = Includes(document, "FrameworkReference").Contains(AspNetCoreFramework)
            || (string?)document.Root?.Attribute("Sdk") == WebSdk;
        return new(Path.GetFileNameWithoutExtension(path), [.. references], usesAspNetCore);
    }

    private static IEnumerable<string> Includes(XDocument document, string element) =>
        document.Descendants(element).Select(static item => (string)item.Attribute("Include")!);
}
