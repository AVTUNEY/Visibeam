namespace Visibeam.Client;

public sealed record SiteActivity
{
    public required DateTimeOffset? FirstEventAt { get; init; }

    public required DateTimeOffset? LastEventAt { get; init; }

    public required long ActiveVisitors { get; init; }
}
