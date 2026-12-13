using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Visibeam.Domain.Branding;
using Visibeam.Domain.Networks;
using Visibeam.Ingestion;
using Visibeam.Storage;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Tests.Hosting;

public sealed partial class ConfigurationTests
{
    private const string SectionName = "Section";
    private const string None = "none";
    private const int ShortestMeaning = 10;

    private static readonly Assembly[] _parts =
        [typeof(BrandingOptions).Assembly, typeof(CollectionOptions).Assembly, typeof(DatabaseOptions).Assembly, typeof(ProxyOptions).Assembly];

    [Fact]
    public void Document_NamesEverySettingWithItsDefault()
    {
        var documented = Row().Matches(File.ReadAllText(Path.Combine(Root(), "docs", "configuration.md")))
            .ToDictionary(static row => row.Groups["name"].Value, static row => row.Groups["default"].Value.Replace("`", "", StringComparison.Ordinal));
        var known = Options().SelectMany(static options => Settings(options)).ToDictionary(static setting => setting.Name, static setting => setting.Default);

        Assert.True(known.Count > 30);
        Assert.Equal(known.OrderBy(static setting => setting.Key, StringComparer.Ordinal), documented.OrderBy(static setting => setting.Key, StringComparer.Ordinal));
    }

    [Fact]
    public void Document_SaysWhatEverySettingDoes() => Assert.All(
        Row().Matches(File.ReadAllText(Path.Combine(Root(), "docs", "configuration.md"))),
        static row => Assert.True(row.Groups["meaning"].Value.Length > ShortestMeaning, row.Value));

    [Fact]
    public void TrustedNetworks_ReplaceTheStandardOnes()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection([new("Proxy:Trusted:0", "203.0.113.0/24")]).Build();

        Assert.Equal(["203.0.113.0/24"], PrivateNetworks.OrChosen(configuration.GetSection(ProxyOptions.Section).Get<ProxyOptions>()!.Trusted));
        Assert.Equal(PrivateNetworks.All, PrivateNetworks.OrChosen(new ProxyOptions().Trusted));
    }

    private static IEnumerable<Type> Options() => _parts.SelectMany(static part => part.GetExportedTypes())
        .Where(static type => type.GetField(SectionName, BindingFlags.Public | BindingFlags.Static) is { IsLiteral: true });

    private static IEnumerable<(string Name, string Default)> Settings(Type options)
    {
        var section = options.GetField(SectionName)!.GetRawConstantValue();
        var standard = Activator.CreateInstance(options);
        return options.GetProperties().Where(static property => property.CanWrite)
            .Select(property => ($"{section}:{property.Name}", Text(property.GetValue(standard))));
    }

    private static string Text(object? value) => value switch
    {
        null or "" or System.Collections.IDictionary { Count: 0 } => None,
        bool isOn => isOn ? "true" : "false",
        IList<string> items => items.Count == 0 ? None : string.Join(", ", items),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
    };

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Visibeam.slnx")))
        {
            folder = folder.Parent;
        }

        return folder!.FullName;
    }

    [GeneratedRegex(@"^\| `(?<name>[A-Za-z]+:[A-Za-z]+)` \| (?<default>[^|]+) \| (?<meaning>[^|]+) \|$", RegexOptions.Multiline)]
    private static partial Regex Row();
}
