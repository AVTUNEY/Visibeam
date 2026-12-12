using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Demo;

internal static class DemoAudience
{
    private static readonly string[] _phones = ["390x844", "393x852", "412x915", "360x800"];
    private static readonly string[] _desktops = ["1920x1080", "1440x900", "2560x1440", "1536x864"];

    private static readonly DemoClient _chromeWindows = new(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36", _desktops);

    private static readonly DemoClient _chromeMac = new(
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36", _desktops);

    private static readonly DemoClient _safariMac = new(
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.5 Safari/605.1.15", _desktops);

    private static readonly DemoClient _edge = new(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 Edg/140.0.0.0", _desktops);

    private static readonly DemoClient _firefoxLinux = new("Mozilla/5.0 (X11; Linux x86_64; rv:142.0) Gecko/20100101 Firefox/142.0", _desktops);

    private static readonly DemoClient _iphone = new(
        "Mozilla/5.0 (iPhone; CPU iPhone OS 18_5 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.5 Mobile/15E148 Safari/604.1", _phones);

    private static readonly DemoClient _android = new(
        "Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36", _phones);

    private static readonly DemoClient _samsung = new(
        "Mozilla/5.0 (Linux; Android 15; SM-S931B) AppleWebKit/537.36 (KHTML, like Gecko) SamsungBrowser/28.0 Chrome/130.0.0.0 Mobile Safari/537.36", _phones);

    private static readonly DemoClient _ipad = new(
        "Mozilla/5.0 (iPad; CPU OS 18_5 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.5 Mobile/15E148 Safari/604.1", ["820x1180", "810x1080"]);

    private static readonly DemoPlace _tbilisi = new("GE", "GE-TB", "Tbilisi", "ka-GE", "GEL");
    private static readonly DemoPlace _batumi = new("GE", "GE-AJ", "Batumi", "ka-GE", "GEL");
    private static readonly DemoPlace _berlin = new("DE", "DE-BE", "Berlin", "de-DE", "EUR");
    private static readonly DemoPlace _munich = new("DE", "DE-BY", "Munich", "de-DE", "EUR");
    private static readonly DemoPlace _paris = new("FR", "FR-IDF", "Paris", "fr-FR", "EUR");
    private static readonly DemoPlace _amsterdam = new("NL", "NL-NH", "Amsterdam", "nl-NL", "EUR");
    private static readonly DemoPlace _warsaw = new("PL", "PL-14", "Warsaw", "pl-PL", "EUR");
    private static readonly DemoPlace _london = new("GB", "GB-ENG", "London", "en-GB", "GBP");
    private static readonly DemoPlace _newYork = new("US", "US-NY", "New York", "en-US", "USD");
    private static readonly DemoPlace _sanFrancisco = new("US", "US-CA", "San Francisco", "en-US", "USD");
    private static readonly DemoPlace _austin = new("US", "US-TX", "Austin", "en-US", "USD");
    private static readonly DemoPlace _toronto = new("CA", "CA-ON", "Toronto", "en-CA", "USD");
    private static readonly DemoPlace _bengaluru = new("IN", "IN-KA", "Bengaluru", "en-IN", "USD");
    private static readonly DemoPlace _sydney = new("AU", "AU-NSW", "Sydney", "en-AU", "USD");

    public static Weighted<DemoClient> AtHome { get; } = new(
        [(_iphone, 33), (_android, 27), (_samsung, 8), (_ipad, 5), (_chromeWindows, 13), (_chromeMac, 5), (_safariMac, 6), (_edge, 3)]);

    public static Weighted<DemoClient> AtWork { get; } = new(
        [(_chromeMac, 29), (_chromeWindows, 24), (_safariMac, 11), (_firefoxLinux, 10), (_edge, 9), (_iphone, 9), (_android, 8)]);

    public static Weighted<DemoPlace> Regional { get; } = new(
        [(_tbilisi, 34), (_batumi, 8), (_berlin, 14), (_munich, 6), (_paris, 8), (_amsterdam, 6), (_warsaw, 6), (_london, 9), (_newYork, 9)]);

    public static Weighted<DemoPlace> Worldwide { get; } = new(
        [(_newYork, 15), (_sanFrancisco, 16), (_austin, 7), (_toronto, 6), (_london, 13), (_berlin, 11), (_amsterdam, 6), (_paris, 6), (_warsaw, 4), (_bengaluru, 9), (_sydney, 5), (_tbilisi, 2)]);

    public static Weighted<DemoPlace> Coastal { get; } = new(
        [(_london, 38), (_newYork, 18), (_sanFrancisco, 8), (_toronto, 9), (_sydney, 11), (_amsterdam, 6), (_berlin, 6), (_paris, 4)]);
}
