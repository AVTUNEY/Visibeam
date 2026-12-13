namespace Visibeam.Web.Api.Contracts;

internal sealed record PropertyOverview(Period Period, long Holders, long Values, IReadOnlyList<PropertyNameCount> Items);
