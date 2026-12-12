using Visibeam.Components.Marks;
using Visibeam.Domain.Events;

namespace Visibeam.Components.Tests;

public sealed class MarkTests
{
    [Theory]
    [InlineData("GE", "flags/ge.svg")]
    [InlineData("XK", "flags/xk.svg")]
    public void Flag_ExistsForCountries(string code, string expected) => Assert.EndsWith(expected, Mark.Flag(code)!.Path, StringComparison.Ordinal);

    [Theory]
    [InlineData(null)]
    [InlineData("ZZ")]
    [InlineData("ge")]
    [InlineData("../x")]
    public void Flag_IsMissingForAnythingElse(string? code) => Assert.Null(Mark.Flag(code));

    [Theory]
    [InlineData("google.ge", "google")]
    [InlineData("gemini.google.com", "googlegemini")]
    [InlineData("l.instagram.com", "instagram")]
    [InlineData("mail.google.com", "gmail")]
    [InlineData("search.yahoo.com", "search")]
    [InlineData("grok.com", "assistant")]
    [InlineData("vimeo.com", "vimeo")]
    [InlineData("netflix.com", "site")]
    [InlineData("notgithub.com", "site")]
    public void Referrer_IsMatchedByWholeDomainLabels(string domain, string expected) =>
        Assert.EndsWith($"marks/{expected}.svg", Mark.Referrer(domain).Path, StringComparison.Ordinal);

    [Fact]
    public void EveryMark_HasAFile()
    {
        var root = FindRoot();
        string[] browsers = ["Chrome", "Safari", "Firefox", "Opera", "Samsung Internet", "KakaoTalk", "Facebook", "Instagram", "MIUI", "Android Browser", "Edge"];
        string[] systems = ["iOS", "Android", "ChromeOS", "Linux", "Windows 7", "Other"];
        string[] devices = ["desktop", "laptop", "mobile", "tablet", "tv", "console"];
        var marks = browsers.Select(Mark.Browser).Concat(systems.Select(Mark.OperatingSystem)).Concat(devices.Select(Mark.Device))
            .Append(Mark.Referrer("blog.example")).Concat(Enum.GetValues<Channel>().Select(Mark.Channel)).Append(Mark.Flag("GE")!);

        Assert.DoesNotContain(marks, mark => !File.Exists(Path.Combine(root, mark.Path.Replace("_content/Visibeam.Components/", "", StringComparison.Ordinal))));
        Assert.DoesNotContain(ReferrerMarks.All, name => !File.Exists(Path.Combine(root, "marks", $"{name}.svg")));
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Visibeam.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory.FullName, "src", "Visibeam.Components", "wwwroot");
    }
}
