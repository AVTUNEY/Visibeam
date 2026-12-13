using Visibeam.Domain.Boards;
using Visibeam.Domain.Monitoring;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Features.Boards;

public static class PartDefaults
{
    public static BoardPart Of(BoardPartKind kind, Site? site, Guid? id = null)
    {
        var (width, height) = kind switch
        {
            BoardPartKind.Figures => (BoardWidth.Full, BoardHeight.Low),
            BoardPartKind.Chart => (BoardWidth.TwoThirds, BoardHeight.Medium),
            BoardPartKind.Now => (BoardWidth.Third, BoardHeight.Medium),
            BoardPartKind.Goal or BoardPartKind.Words => (BoardWidth.Half, BoardHeight.Low),
            _ => (BoardWidth.Half, BoardHeight.Medium),
        };
        return new(id ?? Guid.CreateVersion7(), kind)
        {
            SiteId = BoardPartRules.NeedsSite(kind) ? site?.Id : null,
            Width = width,
            Height = height,
            Field = kind is BoardPartKind.List or BoardPartKind.Campaigns && site is not null ? BoardPartRules.Fields(kind, site.Kind)[0] : null,
            Vital = kind == BoardPartKind.Vital ? WebVital.Lcp : null,
        };
    }
}
