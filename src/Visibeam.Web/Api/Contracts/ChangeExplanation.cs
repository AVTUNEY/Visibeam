using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Contracts;

internal sealed record ChangeExplanation(
    Period Period,
    Period ComparedPeriod,
    HeadlineMetric Metric,
    long Now,
    long Before,
    long Difference,
    double NormalVariation,
    bool HasMoved,
    IReadOnlyList<ExplanationCause> Causes);
