using System.Globalization;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Features.Signals;

internal static class CultureScope
{
    public static async Task<T> RunAsync<T>(string? language, Func<Task<T>> work)
    {
        var culture = Languages.All.FirstOrDefault(item => item.Name == language, Languages.All[0]);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        return await work();
    }
}
