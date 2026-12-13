namespace Visibeam.Web.Accounts;

public static class BrowserNames
{
    private static readonly (string Part, string Name)[] _browsers =
        [("Edg", "Edge"), ("OPR/", "Opera"), ("Firefox/", "Firefox"), ("FxiOS/", "Firefox"), ("CriOS/", "Chrome"), ("Chrome/", "Chrome"), ("Safari/", "Safari")];

    private static readonly (string Part, string Name)[] _systems =
        [("iPhone", "iPhone"), ("iPad", "iPad"), ("Android", "Android"), ("Windows", "Windows"), ("Mac OS X", "macOS"), ("CrOS", "ChromeOS"), ("Linux", "Linux")];

    public static string? Of(string? userAgent)
    {
        var parts = new[] { Find(_browsers, userAgent), Find(_systems, userAgent) }.OfType<string>().ToArray();
        return parts.Length == 0 ? null : string.Join(", ", parts);
    }

    private static string? Find((string Part, string Name)[] known, string? userAgent) =>
        known.FirstOrDefault(item => userAgent?.Contains(item.Part, StringComparison.Ordinal) == true).Name;
}
