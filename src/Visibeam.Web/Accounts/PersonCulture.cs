using System.Globalization;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Accounts;

internal static class PersonCulture
{
    public static void UsePersonCulture(this WebApplication app) => app.Use(static async (context, next) =>
    {
        if (Languages.All.FirstOrDefault(culture => culture.Name == context.User.Culture()) is { } language)
        {
            CultureInfo.CurrentCulture = language;
            CultureInfo.CurrentUICulture = language;
        }

        if (context.User.FirstDayOfWeek() is { } firstDay)
        {
            var culture = (CultureInfo)CultureInfo.CurrentCulture.Clone();
            culture.DateTimeFormat.FirstDayOfWeek = firstDay;
            CultureInfo.CurrentCulture = culture;
        }

        await next(context);
    });
}
