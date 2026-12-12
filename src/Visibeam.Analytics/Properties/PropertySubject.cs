using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Properties;

public sealed record PropertySubject(PropertyOwner Owner, string? EventName = null)
{
    public static PropertySubject Sessions { get; } = new(PropertyOwner.Session);

    public static PropertySubject Events(string? name) => new(PropertyOwner.Event, name);
}
