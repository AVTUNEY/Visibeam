namespace Visibeam.Web.Features.Sessions;

internal sealed record SessionFigure(string Label, long Now, long? Before)
{
    public double? Change => Before is { } before and > 0 ? (double)(Now - before) / before : null;
}
