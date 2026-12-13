using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Lists;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Reports;

public sealed class ValueNames(IStringLocalizer<Text> text)
{
    private static readonly FilterField[] _named = [FilterField.Country, FilterField.Language, FilterField.Device, FilterField.Channel];
    private static readonly string[] _devices = ["desktop", "laptop", "mobile", "tablet", "tv", "console"];

    public static bool Has(FilterField field) => _named.Contains(field);

    public string Of(ListKind kind, string value) => Of(ListFields.Of(kind), value);

    public IReadOnlyDictionary<FilterField, IReadOnlyDictionary<string, string>> For(IEnumerable<FilterField> fields) =>
        fields.Where(Has).Distinct().ToDictionary(
            static field => field, field => (IReadOnlyDictionary<string, string>)Codes(field).ToDictionary(static code => code, code => Of(field, code)));

    public string Of(FilterField field, string value) => field switch
    {
        FilterField.Country => Country(value),
        FilterField.Language => Language(value),
        FilterField.Device => Device(value),
        FilterField.Channel => Channel(value),
        _ => value,
    };

    public string CodeOf(FilterField field, string typed) => Has(field)
        ? Codes(field).FirstOrDefault(code => string.Equals(Of(field, code), typed, StringComparison.OrdinalIgnoreCase)) ?? typed
        : typed;

    public IReadOnlyList<string>? Matching(FilterField field, string typed) => Has(field)
        ? [.. Codes(field).Where(code => Of(field, code).Contains(typed, StringComparison.CurrentCultureIgnoreCase) || (field != FilterField.Channel && string.Equals(code, typed, StringComparison.OrdinalIgnoreCase)))]
        : null;

    public static string Country(string code) => LocalNames.Current.Regions.GetValueOrDefault(code, code);

    private static IEnumerable<string> Codes(FilterField field) => field switch
    {
        FilterField.Country => LocalNames.Current.Regions.Keys,
        FilterField.Language => LocalNames.Current.Languages.Keys,
        FilterField.Device => _devices,
        _ => Enum.GetValues<Channel>().Where(static channel => channel != Domain.Events.Channel.Unknown).Select(static channel => $"{(short)channel}"),
    };

    private static string Language(string code) => LocalNames.Current.Languages.GetValueOrDefault(code, code);

    private string Channel(string value) =>
        short.TryParse(value, CultureInfo.InvariantCulture, out var number) && Enum.IsDefined((Channel)number) ? text[$"Channel{(Channel)number}"] : value;

    private string Device(string value)
    {
        var name = text[$"Device{value[..1].ToUpperInvariant()}{value[1..]}"];
        return name.ResourceNotFound ? value : name;
    }
}
