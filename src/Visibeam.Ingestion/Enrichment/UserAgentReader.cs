namespace Visibeam.Ingestion.Enrichment;

internal static class UserAgentReader
{
    private const string Desktop = "desktop";
    private const string Laptop = "laptop";
    private const string Mobile = "mobile";
    private const string Tablet = "tablet";
    private const string Television = "tv";
    private const string Console = "console";
    private const int WidestLaptopScreen = 1920;

    private static readonly UserAgentRule[] _browsers =
    [
        new("Edge Legacy", "Edge/"),
        new("Edge iOS", "EdgiOS/"),
        new("Yandex", "YaBrowser/"),
        new("KakaoTalk", "KAKAOTALK"),
        new("Samsung Internet", "SamsungBrowser/"),
        new("Silk", "Silk/"),
        new("MIUI", "MiuiBrowser/"),
        new("Edge", "Edg"),
        new("Facebook", "FBAN/"),
        new("Facebook", "FBAV/"),
        new("Instagram", "Instagram "),
        new("Opera", "OPR/"),
        new("Opera Mini", "Opera Mini"),
        new("Opera", "Opera"),
        new("Chrome WebView", "; wv)", Also: "Chrome/"),
        new("Chrome", "Chrome/"),
        new("Chrome", "Chromium/"),
        new("Chrome iOS", "CriOS/"),
        new("Firefox", "Firefox/"),
        new("Firefox iOS", "FxiOS/"),
        new("Internet Explorer", "MSIE "),
        new("Internet Explorer", "Trident/7.0"),
        new("Android Browser", "Android", Also: "Version/"),
        new("Safari", "Safari/", Also: "Version/"),
        new("iOS WebView", "AppleWebKit/", Also: "Mobile/"),
    ];

    private static readonly UserAgentRule[] _systems =
    [
        new("Windows Phone", "Windows Phone"),
        new("iOS", "iPhone"),
        new("iOS", "iPad"),
        new("iOS", "iPod"),
        new("Android", "Android"),
        new("Windows 10/11", "Windows NT 10.0"),
        new("Windows 8.1", "Windows NT 6.3"),
        new("Windows 8", "Windows NT 6.2"),
        new("Windows 7", "Windows NT 6.1"),
        new("Windows", "Windows"),
        new("ChromeOS", "CrOS"),
        new("macOS", "Macintosh"),
        new("Linux", "Linux"),
        new("Linux", "X11"),
    ];

    private static readonly UserAgentRule[] _devices =
    [
        new(Television, "SmartTV"),
        new(Television, "SMART-TV"),
        new(Television, "AppleTV"),
        new(Television, "GoogleTV"),
        new(Television, "BRAVIA"),
        new(Television, "Web0S"),
        new(Television, "AFT", Also: "Android"),
        new(Console, "PlayStation"),
        new(Console, "Xbox"),
        new(Console, "Nintendo"),
        new(Mobile, "Opera Mini"),
        new(Tablet, "iPad"),
        new(Tablet, "Tablet"),
        new(Tablet, "Silk/", Without: "Mobile"),
        new(Tablet, "Android", Without: "Mobile"),
        new(Mobile, "iPhone"),
        new(Mobile, "iPod"),
        new(Mobile, "Mobile"),
    ];

    public static string? Browser(string userAgent) => FirstMatch(_browsers, userAgent);

    public static string? OperatingSystem(string userAgent) => FirstMatch(_systems, userAgent);

    public static string Device(string userAgent, string? screen) =>
        FirstMatch(_devices, userAgent) ?? (IsLaptopScreen(screen) ? Laptop : Desktop);

    private static bool IsLaptopScreen(string? screen)
    {
        var separator = screen?.IndexOf('x', StringComparison.Ordinal) ?? -1;
        return separator > 0 && int.TryParse(screen.AsSpan(0, separator), out var width) && width <= WidestLaptopScreen;
    }

    private static string? FirstMatch(UserAgentRule[] rules, string userAgent)
    {
        foreach (var rule in rules)
        {
            if (rule.Matches(userAgent))
            {
                return rule.Name;
            }
        }

        return null;
    }
}
