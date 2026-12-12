using Visibeam.Analytics.Attribution;
using Visibeam.Analytics.Events;
using Visibeam.Analytics.Lists;

namespace Visibeam.Web.Features.Attribution;

public sealed record AttributionData
{
    public AttributionResult? Result { get; init; }

    public IReadOnlyList<EventName>? Events { get; init; }

    public IReadOnlyList<ListRow>? Pages { get; init; }
}
