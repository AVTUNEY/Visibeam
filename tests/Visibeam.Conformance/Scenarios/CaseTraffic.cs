namespace Visibeam.Conformance.Scenarios;

public sealed class CaseTraffic
{
    public int Seed { get; set; }

    public int Visitors { get; set; }

    public int Visits { get; set; }

    public required string From { get; set; }

    public int Days { get; set; }
}
