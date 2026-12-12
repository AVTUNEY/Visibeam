using Visibeam.Web.Accounts;

namespace Visibeam.Web.Hosting;

public static class BrowserTimeZone
{
    public const string Script =
        $"document.cookie='{ViewerPreferences.TimeZoneCookie}='+Intl.DateTimeFormat().resolvedOptions().timeZone+';path=/;max-age=31536000;samesite=lax'";
}
