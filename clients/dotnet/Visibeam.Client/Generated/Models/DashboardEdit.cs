namespace Visibeam.Client;

public sealed record DashboardEdit
{
    public required IReadOnlyList<BoardItem> Parts { get; init; }

    public DateTimeOffset? BasedOn { get; init; }
}
