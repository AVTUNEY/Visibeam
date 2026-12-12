using Visibeam.DataSeeder.Sampling;
using Visibeam.Domain.Events;

namespace Visibeam.DataSeeder.Bulk;

internal static class BulkCatalog
{
    private static readonly string[] _phones = ["390x844", "393x852", "412x915", "360x800", "430x932"];
    private static readonly string[] _desktops = ["1920x1080", "1440x900", "2560x1440", "1536x864", "1366x768"];

    public static Weighted<BulkClient> Clients { get; } = new(
    [
        (new("Chrome", "Windows 10/11", "desktop", _desktops), 27),
        (new("Chrome", "macOS", "desktop", _desktops), 11),
        (new("Safari", "macOS", "desktop", _desktops), 7),
        (new("Edge", "Windows 10/11", "desktop", _desktops), 7),
        (new("Firefox", "Windows 10/11", "desktop", _desktops), 3),
        (new("Firefox", "Linux", "desktop", _desktops), 1.5),
        (new("Safari", "iOS", "mobile", _phones), 19),
        (new("Chrome", "Android", "mobile", _phones), 18),
        (new("Samsung Internet", "Android", "mobile", _phones), 3),
        (new("Chrome iOS", "iOS", "mobile", _phones), 2),
        (new("Instagram", "iOS", "mobile", _phones), 1),
        (new("Safari", "iOS", "tablet", ["820x1180", "810x1080"]), 1.5),
    ]);

    public static Weighted<BulkPlace> Places { get; } = new(
    [
        (new("US", "US-CA", "San Francisco", "en-US"), 9), (new("US", "US-NY", "New York", "en-US"), 10),
        (new("US", "US-TX", "Austin", "en-US"), 6), (new("US", "US-IL", "Chicago", "en-US"), 5),
        (new("DE", "DE-BE", "Berlin", "de-DE"), 6), (new("DE", "DE-BY", "Munich", "de-DE"), 4),
        (new("GB", "GB-ENG", "London", "en-GB"), 8), (new("GB", "GB-SCT", "Edinburgh", "en-GB"), 2),
        (new("FR", "FR-IDF", "Paris", "fr-FR"), 5), (new("FR", "FR-ARA", "Lyon", "fr-FR"), 2),
        (new("NL", "NL-NH", "Amsterdam", "nl-NL"), 3), (new("PL", "PL-14", "Warsaw", "pl-PL"), 3),
        (new("ES", "ES-MD", "Madrid", "es-ES"), 3), (new("ES", "ES-CT", "Barcelona", "ca-ES"), 2),
        (new("IT", "IT-25", "Milan", "it-IT"), 3), (new("SE", "SE-AB", "Stockholm", "sv-SE"), 2),
        (new("GE", "GE-TB", "Tbilisi", "ka-GE"), 4), (new("GE", "GE-AJ", "Batumi", "ka-GE"), 1),
        (new("IN", "IN-KA", "Bengaluru", "en-IN"), 5), (new("IN", "IN-MH", "Mumbai", "en-IN"), 4),
        (new("BR", "BR-SP", "Sao Paulo", "pt-BR"), 4), (new("CA", "CA-ON", "Toronto", "en-CA"), 3),
        (new("AU", "AU-NSW", "Sydney", "en-AU"), 3), (new("JP", "JP-13", "Tokyo", "ja-JP"), 3),
    ]);

    public static Weighted<BulkSource> Sources { get; } = new(
    [
        (new(Channel.Unknown), 38),
        (new(Channel.OrganicSearch, "google.com", "/"), 26),
        (new(Channel.OrganicSearch, "bing.com", "/search"), 3),
        (new(Channel.OrganicSearch, "duckduckgo.com", "/"), 2),
        (new(Channel.OrganicSocial, "linkedin.com", "/feed/"), 3),
        (new(Channel.OrganicSocial, "reddit.com", "/r/webdev/"), 3),
        (new(Channel.OrganicSocial, "t.co", "/"), 2),
        (new(Channel.OrganicSocial, "facebook.com", "/"), 3),
        (new(Channel.Assistant, "chatgpt.com", "/"), 3),
        (new(Channel.OrganicVideo, "youtube.com", "/watch"), 1.5),
        (new(Channel.Referral, "github.com", "/"), 3),
        (new(Channel.Referral, "stackoverflow.com", "/questions"), 2),
        (new(Channel.Email, "newsletter", null, "email", "weekly-digest"), 4),
        (new(Channel.PaidAds, "google.com", "/", "cpc", "brand", "EAIaIQobChMI"), 5),
        (new(Channel.PaidSocial, "facebook.com", "/", "paid_social", "retargeting"), 2),
    ]);

    public static Weighted<BulkAction> Actions { get; } = new(
    [
        (new("scroll-depth", NumberKey: "percent"), 30),
        (new("outbound-click", "target", "docs"), 20),
        (new("search", "term", "pricing"), 16),
        (new("signup", "plan", "starter"), 9),
        (new("download", "format", "pdf"), 10),
        (new("add-to-cart", NumberKey: "price"), 10),
        (new("purchase", "currency", "EUR", "revenue", IsPurchase: true), 5),
    ]);
}
