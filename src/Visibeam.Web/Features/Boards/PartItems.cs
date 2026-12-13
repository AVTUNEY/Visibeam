using Visibeam.Components.Arranging;
using Visibeam.Domain.Boards;

namespace Visibeam.Web.Features.Boards;

internal static class PartItems
{
    public static IReadOnlyList<ArrangeItem<BoardPart>> Of(IEnumerable<BoardPart> parts, PartNames names) =>
        [.. parts.Select(part => new ArrangeItem<BoardPart>(part.Id, Name(part, names), (int)part.Width, (int)part.Height, part))];

    public static string Name(BoardPart part, PartNames names) => names.Title(part) is { Length: > 0 } title ? title : names.Kind(part.Kind);
}
