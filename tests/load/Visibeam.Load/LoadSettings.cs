using System.Globalization;
using Microsoft.Extensions.Configuration;
using Visibeam.Storage;

namespace Visibeam.Load;

internal sealed class LoadSettings
{
    private static readonly Dictionary<string, string> _switches = new(StringComparer.Ordinal)
    {
        ["--url"] = nameof(Url),
        ["--rates"] = nameof(Rates),
        ["--seconds"] = nameof(Seconds),
        ["--warm-up"] = nameof(WarmUpSeconds),
        ["--sites"] = nameof(Sites),
        ["--seed"] = nameof(Seed),
        ["--days"] = nameof(Days),
        ["--until"] = nameof(Until),
        ["--zone"] = nameof(Zone),
        ["--runs"] = nameof(Runs),
        ["--page"] = nameof(FilterPage),
        ["--only"] = nameof(Only),
    };

    public string Url { get; set; } = "http://127.0.0.1:5181/api/collect";

    public string Rates { get; set; } = "2000";

    public int Seconds { get; set; } = 120;

    public int WarmUpSeconds { get; set; } = 10;

    public string Sites { get; set; } = "";

    public int Seed { get; set; } = 1;

    public int Days { get; set; } = 30;

    public DateTimeOffset? Until { get; set; }

    public string Zone { get; set; } = "UTC";

    public int Runs { get; set; } = 30;

    public string? FilterPage { get; set; }

    public string? Only { get; set; }

    public DatabaseOptions Database { get; set; } = new();

    public IReadOnlyList<int> RateSteps => [.. Split(Rates).Select(static rate => int.Parse(rate, CultureInfo.InvariantCulture))];

    public IReadOnlyList<Guid> SiteIds => [.. Split(Sites).Select(Guid.Parse)];

    public static LoadSettings Read(string[] arguments) =>
        new ConfigurationBuilder().AddEnvironmentVariables().AddCommandLine(arguments, _switches).Build().Get<LoadSettings>() ?? new();

    private static string[] Split(string list) => list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
