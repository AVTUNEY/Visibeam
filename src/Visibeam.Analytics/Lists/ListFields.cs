using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Lists;

public static class ListFields
{
    public static FilterField Of(ListKind kind) => kind switch
    {
        ListKind.Pages => FilterField.Path,
        ListKind.EntryPages => FilterField.EntryPage,
        ListKind.ExitPages => FilterField.ExitPage,
        ListKind.Titles => FilterField.Title,
        ListKind.Referrers => FilterField.Referrer,
        ListKind.ReferrerBrands => FilterField.ReferrerBrand,
        ListKind.Channels => FilterField.Channel,
        ListKind.Browsers => FilterField.Browser,
        ListKind.OperatingSystems => FilterField.OperatingSystem,
        ListKind.Devices => FilterField.Device,
        ListKind.Screens => FilterField.Screen,
        ListKind.Languages => FilterField.Language,
        ListKind.Countries => FilterField.Country,
        ListKind.Regions => FilterField.Region,
        ListKind.Cities => FilterField.City,
        ListKind.Hostnames => FilterField.Hostname,
        ListKind.Tags => FilterField.Tag,
        ListKind.Queries => FilterField.Query,
        ListKind.FullPages => FilterField.FullPath,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The list has no field."),
    };
}
