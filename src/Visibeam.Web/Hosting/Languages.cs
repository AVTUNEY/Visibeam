using System.Globalization;

namespace Visibeam.Web.Hosting;

public static class Languages
{
    public static IReadOnlyList<CultureInfo> All { get; } = [CultureInfo.GetCultureInfo("en"), CultureInfo.GetCultureInfo("ka")];
}
