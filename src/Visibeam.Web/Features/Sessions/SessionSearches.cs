using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Sessions;

public static class SessionSearches
{
    private static readonly string[] _devices = ["desktop", "laptop", "mobile", "tablet", "tv", "console"];

    public static SessionSearch? For(string typed, IStringLocalizer<Text> text)
    {
        if (typed.Length == 0)
        {
            return null;
        }

        var names = new ValueNames(text);
        return new(
            typed,
            [.. LocalNames.Current.Regions.Where(region => Has(region.Value, typed)).Select(static region => region.Key)],
            [.. _devices.Where(device => Has(names.Of(FilterField.Device, device), typed))]);
    }

    private static bool Has(string name, string typed) =>
        CultureInfo.CurrentCulture.CompareInfo.IndexOf(name, typed, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
