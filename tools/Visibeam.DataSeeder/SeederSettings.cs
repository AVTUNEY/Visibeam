using Microsoft.Extensions.Configuration;
using Visibeam.DataSeeder.Bulk;
using Visibeam.DataSeeder.Demo;
using Visibeam.Storage;

namespace Visibeam.DataSeeder;

internal sealed class SeederSettings
{
    private static readonly Dictionary<string, string> _switches = new(StringComparer.Ordinal)
    {
        ["--owner"] = $"{DatabaseOptions.Section}:{nameof(DatabaseOptions.OwnerConnection)}",
        ["--collector"] = $"{DatabaseOptions.Section}:{nameof(DatabaseOptions.CollectorConnection)}",
        ["--seed"] = nameof(Seed),
        ["--until"] = nameof(Until),
        ["--events"] = nameof(Events),
        ["--months"] = nameof(Months),
        ["--workers"] = nameof(Workers),
        ["--workspace"] = nameof(Workspace),
        ["--sites"] = nameof(Sites),
        ["--create"] = nameof(Create),
        ["--share"] = nameof(Share),
    };

    public int Seed { get; set; } = 1;

    public DateTimeOffset? Until { get; set; }

    public long Events { get; set; } = 50_000_000;

    public int Months { get; set; } = 13;

    public int Workers { get; set; } = 4;

    public string? Workspace { get; set; }

    public string? Sites { get; set; }

    public bool Create { get; set; }

    public bool Share { get; set; }

    public DatabaseOptions Database { get; set; } = new();

    public BulkOptions Bulk(DateTimeOffset now) => new(Events, Months, Seed, Until ?? now, Workers);

    public DemoOptions Demo(DateTimeOffset now) => new(Seed, Until ?? now, Months);

    public static SeederSettings Read(string[] arguments) =>
        new ConfigurationBuilder().AddEnvironmentVariables().AddCommandLine(arguments, _switches).Build().Get<SeederSettings>() ?? new();
}
