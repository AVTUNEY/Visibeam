using Visibeam.Analytics.Journeys;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Scenarios;

public sealed record BehaviourRequest(ReportStep? Goal, SavedReportDefinition? Funnel, FilterField? By, JourneyRequest? Journey, bool WantsRetention);
