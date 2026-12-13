using Visibeam.Analytics.Attribution;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Attribution(
    Period Period, AttributionModel Model, long Conversions, long Visitors, long Visits, long FromKnownSource, IReadOnlyList<AttributionCredit> Credits);
