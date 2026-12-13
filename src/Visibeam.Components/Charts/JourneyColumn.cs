namespace Visibeam.Components.Charts;

public sealed record JourneyColumn(string Title, string Total, string? Note, IReadOnlyList<JourneyBlock> Blocks);
