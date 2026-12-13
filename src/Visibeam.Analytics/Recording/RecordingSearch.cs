using Visibeam.Analytics.Sessions;

namespace Visibeam.Analytics.Recording;

public sealed record RecordingSearch
{
    public static RecordingSearch All { get; } = new();

    public SessionSearch? Visitor { get; init; }

    public string? Text { get; init; }

    public int LeastSeconds { get; init; }

    public bool IsSaved { get; init; }
}
