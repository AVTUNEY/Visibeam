using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Headline;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Breakdown;

public sealed record BreakdownData(IReadOnlyList<FilterField> Fields, HeadlineResult? Headline, BreakdownResult? Result);
