namespace Visibeam.Web.Api.Contracts;

internal sealed record FunnelValue(NamedValue Value, IReadOnlyList<long> VisitorsPerStep);
