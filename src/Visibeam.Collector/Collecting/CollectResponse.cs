using Visibeam.Collector.Recording;

namespace Visibeam.Collector.Collecting;

internal sealed record CollectResponse(string Status, string? Code = null, string? Message = null)
{
    public RecorderInvitation? Recorder { get; init; }

    public bool? WantsPage { get; init; }

    public static CollectResponse Stored { get; } = new("stored");

    public static CollectResponse Ignored { get; } = new("ignored");

    public static CollectResponse Retry { get; } = new("retry", "unavailable", "The event was not stored. Send it again with the same id.");

    public static CollectResponse Failed { get; } = new("rejected", "not_storable", "The event could not be stored.");

    public static CollectResponse Unreadable { get; } = new("rejected", "json_invalid", "The body is not a valid event.");

    public static CollectResponse TooMany { get; } = new("rejected", "batch_too_large", "A batch holds at most 500 events.");
}
