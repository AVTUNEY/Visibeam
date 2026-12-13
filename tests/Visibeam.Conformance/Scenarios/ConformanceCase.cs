using Visibeam.Domain.Sites;

namespace Visibeam.Conformance.Scenarios;

public sealed class ConformanceCase
{
    public const string DefaultHost = "shop.example";

    public string Name { get; set; } = "";

    public required string Description { get; set; }

    public bool CarryToken { get; set; }

    public string Host { get; set; } = DefaultHost;

    public SiteKind Kind { get; set; }

    public Dictionary<string, CaseVisitor> Visitors { get; set; } = [];

    public List<CaseEvent> Events { get; set; } = [];

    public CaseTraffic? Traffic { get; set; }

    public List<CaseReport> Reports { get; set; } = [];

    public List<CaseDeviation> Deviations { get; set; } = [];

    public Dictionary<string, string> Expected { get; set; } = [];
}
