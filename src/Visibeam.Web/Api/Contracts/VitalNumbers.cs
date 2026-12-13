using Visibeam.Analytics.Vitals;
using Visibeam.Domain.Monitoring;

namespace Visibeam.Web.Api.Contracts;

internal sealed record VitalNumbers(WebVital Vital, VitalSpread Spread, VitalGrade? Grade, long Good, long Fair, long Poor)
{
    public static VitalNumbers Of(VitalSummary summary) => new(summary.Vital, summary.Spread, summary.Grade, summary.Good, summary.Fair, summary.Poor);
}
