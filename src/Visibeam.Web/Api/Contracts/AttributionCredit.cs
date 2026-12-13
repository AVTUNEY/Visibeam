using Visibeam.Analytics.Attribution;

namespace Visibeam.Web.Api.Contracts;

internal sealed record AttributionCredit(AttributionSource Source, string Value, long Visitors);
