namespace Visibeam.Web.Api.Contracts;

internal sealed record Journeys(Period Period, long Visits, long Paths, IReadOnlyList<Journey> Common);
