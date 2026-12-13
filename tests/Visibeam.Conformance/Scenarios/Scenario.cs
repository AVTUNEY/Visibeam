using Visibeam.Domain.Sites;

namespace Visibeam.Conformance.Scenarios;

public sealed record Scenario(SiteKind Kind, bool CarriesToken, IReadOnlyList<TrafficEvent> Events, IReadOnlyList<ReportRequest> Reports);
