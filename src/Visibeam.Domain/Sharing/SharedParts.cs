using Visibeam.Domain.Boards;

namespace Visibeam.Domain.Sharing;

public static class SharedParts
{
    private static readonly BoardPartKind[] _kinds =
    [
        BoardPartKind.Figures, BoardPartKind.Chart, BoardPartKind.List, BoardPartKind.Map, BoardPartKind.Weekly, BoardPartKind.Now, BoardPartKind.Goal,
        BoardPartKind.Funnel, BoardPartKind.Campaigns, BoardPartKind.Revenue, BoardPartKind.Property, BoardPartKind.Vital, BoardPartKind.Words,
    ];

    public static IReadOnlyList<string> PropertiesOf(BoardPart part, IReadOnlyDictionary<Guid, IReadOnlyList<string>> conditions) => part switch
    {
        { Kind: BoardPartKind.Property, Property: { } key } => [key],
        { ReportId: { } report } => conditions.GetValueOrDefault(report) ?? [],
        _ => [],
    };

    public static BoardLayout Released(BoardLayout layout, IReadOnlyList<string> properties, IReadOnlyDictionary<Guid, IReadOnlyList<string>> conditions) => new()
    {
        Parts = [.. layout.Parts.Where(part => _kinds.Contains(part.Kind) && PropertiesOf(part, conditions).All(properties.Contains))],
    };
}
