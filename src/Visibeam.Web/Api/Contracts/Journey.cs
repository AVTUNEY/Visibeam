namespace Visibeam.Web.Api.Contracts;

internal sealed record Journey(IReadOnlyList<JourneyPoint> Steps, long Visits);
