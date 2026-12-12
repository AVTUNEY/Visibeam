using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Lists;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Reports;

public sealed class ValueNames(IStringLocalizer<Text> text)
{
    public string Of(ListKind kind, string value) => kind switch
    {
        ListKind.Channels => Channel(value),
        ListKind.Countries => Country(value),
        ListKind.Languages => Language(value),
        ListKind.Devices => Device(value),
        _ => value,
    };

    public string Of(FilterField field, string value) => field switch
    {
        FilterField.Country => Country(value),
        FilterField.Language => Language(value),
        FilterField.Device => Device(value),
        FilterField.Channel => Channel(value),
        _ => value,
    };

    public static string Country(string code) => LocalNames.Current.Regions.GetValueOrDefault(code, code);

    private static string Language(string code) => LocalNames.Current.Languages.GetValueOrDefault(code, code);

    private string Channel(string value) =>
        short.TryParse(value, CultureInfo.InvariantCulture, out var number) && Enum.IsDefined((Channel)number) ? text[$"Channel{(Channel)number}"] : value;

    private string Device(string value)
    {
        var name = text[$"Device{value[..1].ToUpperInvariant()}{value[1..]}"];
        return name.ResourceNotFound ? value : name;
    }
}
