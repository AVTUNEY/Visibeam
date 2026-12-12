using Visibeam.Domain.Events;

namespace Visibeam.Components.Marks;

internal static class MarkNames
{
    private const string AnyBrowser = "browser";

    public static string Browser(string name) => name switch
    {
        "Chrome" or "Chrome iOS" or "Chrome WebView" => "googlechrome",
        "Safari" or "Safari iOS" or "iOS WebView" => "safari",
        "Firefox" or "Firefox iOS" => "firefoxbrowser",
        "Opera" or "Opera Mini" => "opera",
        "KakaoTalk" => "kakaotalk",
        "Facebook" => "facebook",
        "Instagram" => "instagram",
        "MIUI" => "xiaomi",
        "Android Browser" => "android",
        _ => AnyBrowser,
    };

    public static string OperatingSystem(string name) => name switch
    {
        "iOS" or "macOS" => "apple",
        "Android" => "android",
        "ChromeOS" => "googlechrome",
        "Linux" => "linux",
        _ when name.StartsWith("Windows", StringComparison.Ordinal) => "windows",
        _ => "desktop",
    };

    public static string Device(string name) => name is "laptop" or "mobile" or "tablet" or "tv" or "console" ? name : "desktop";

    public static string Channel(Channel channel) => channel switch
    {
        Domain.Events.Channel.PaidAds => "ads",
        Domain.Events.Channel.Referral => "referral",
        Domain.Events.Channel.Affiliate => "affiliate",
        Domain.Events.Channel.Sms => "sms",
        Domain.Events.Channel.Assistant => "assistant",
        Domain.Events.Channel.OrganicSearch or Domain.Events.Channel.PaidSearch => "search",
        Domain.Events.Channel.OrganicSocial or Domain.Events.Channel.PaidSocial => "social",
        Domain.Events.Channel.Email => "email",
        Domain.Events.Channel.OrganicShopping or Domain.Events.Channel.PaidShopping => "shopping",
        Domain.Events.Channel.OrganicVideo or Domain.Events.Channel.PaidVideo => "video",
        _ => "direct",
    };
}
