namespace Visibeam.Components.Marks;

public sealed record Mark(string Path, bool IsFlag = false)
{
    private const string Folder = "_content/Visibeam.Components";

    public static Mark? Flag(string? countryCode) =>
        countryCode is not null && FlagCodes.Has(countryCode) ? new($"{Folder}/flags/{countryCode.ToLowerInvariant()}.svg", IsFlag: true) : null;

    public static Mark Browser(string name) => Symbol(MarkNames.Browser(name));

    public static Mark OperatingSystem(string name) => Symbol(MarkNames.OperatingSystem(name));

    public static Mark Device(string name) => Symbol(MarkNames.Device(name));

    public static Mark Channel(Domain.Events.Channel channel) => Symbol(MarkNames.Channel(channel));

    public static Mark Referrer(string domain) => Symbol(ReferrerMarks.For(domain));

    private static Mark Symbol(string name) => new($"{Folder}/marks/{name}.svg");
}
