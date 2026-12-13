using Visibeam.Analytics.Events;
using Visibeam.Analytics.Properties;
using Visibeam.Analytics.Revenue;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Features.Boards;

public sealed record PartOptions
{
    public static PartOptions None { get; } = new();

    public IReadOnlyList<SavedReport> Reports { get; init; } = [];

    public IReadOnlyList<EventName> Events { get; init; } = [];

    public IReadOnlyList<PropertyName> Properties { get; init; } = [];

    public IReadOnlyList<RevenueCurrency> Currencies { get; init; } = [];
}
