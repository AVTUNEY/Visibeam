namespace Visibeam.Web.Features.Events;

internal sealed record EventReadout(string Label, long Value, double? Change, string? Before, EventFigure Shows, bool IsCurrent);
