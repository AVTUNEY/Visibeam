using Visibeam.Analytics.Vitals;

namespace Visibeam.Web.Api.Contracts;

internal sealed record VitalValue(NamedValue Value, string? Country, VitalSpread Spread);
