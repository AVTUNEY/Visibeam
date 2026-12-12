namespace Visibeam.Domain.Reporting;

public sealed record CohortFilter(DateRange Range, CohortAction Action, FilterSet Filters);
