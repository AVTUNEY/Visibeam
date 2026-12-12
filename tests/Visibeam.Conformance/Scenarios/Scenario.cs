namespace Visibeam.Conformance.Scenarios;

public sealed record Scenario(bool CarriesToken, IReadOnlyList<TrafficEvent> Events, IReadOnlyList<ReportRequest> Reports);
