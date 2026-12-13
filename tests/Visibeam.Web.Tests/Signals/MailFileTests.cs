using System.Text;
using Visibeam.Web.Mail;

namespace Visibeam.Web.Tests.Signals;

public sealed class MailFileTests
{
    private static readonly DateTimeOffset _noon = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Headers_KeepOneLineEachWhateverTheNamesHold()
    {
        var file = Write("Sales\r\nBcc: everyone@example.test", "Ada\r\nX-Evil: 1", "ada@example.test>\r\nCc: <x@example.test");

        var headers = file[..file.IndexOf("\r\n\r\n", StringComparison.Ordinal)].Split("\r\n");

        Assert.DoesNotContain(headers, static line => line.StartsWith("Bcc", StringComparison.OrdinalIgnoreCase) || line.StartsWith("Cc", StringComparison.OrdinalIgnoreCase) || line.StartsWith("X-", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(9, headers.Count(static line => !line.StartsWith(' ')));
        Assert.Equal("Sales Bcc: everyone@example.test", Decoded(headers, "Subject: "));
        Assert.All(headers, static line => Assert.True(line.Length <= 200 && line.All(static character => character is >= ' ' and <= '~')));
    }

    [Fact]
    public void LongGeorgianSubject_IsFoldedBetweenLetters()
    {
        var subject = string.Join(' ', Enumerable.Repeat("თქვენი კვირა", 20));

        var headers = Write(subject, "Ada", "ada@example.test").Split("\r\n");

        Assert.Equal(subject, Decoded(headers, "Subject: "));
        Assert.All(headers.Where(static line => line.Contains("=?", StringComparison.Ordinal)), static line => Assert.True(line.Length <= 120));
    }

    [Fact]
    public void File_HasATextAndAnHtmlPart()
    {
        var file = Write("Hello", "Ada", "ada@example.test");

        Assert.Contains("Content-Type: text/plain; charset=utf-8\r\nContent-Transfer-Encoding: base64\r\n\r\n" + Convert.ToBase64String("text ღ"u8), file, StringComparison.Ordinal);
        Assert.Contains("Content-Type: text/html; charset=utf-8\r\nContent-Transfer-Encoding: base64\r\n\r\n" + Convert.ToBase64String("<p>html</p>"u8), file, StringComparison.Ordinal);
        Assert.Contains("List-Unsubscribe: <https://stats.example/unsubscribe/x>\r\n", file, StringComparison.Ordinal);
        Assert.Contains("Date: Tue, 10 Mar 2026 12:00:00 +0000\r\n", file, StringComparison.Ordinal);
    }

    private static string Write(string subject, string name, string address) =>
        MailFile.Write(new("report-1", address, name, subject, "text ღ", "<p>html</p>", "https://stats.example/unsubscribe/x"), "Visibeam", "reports@stats.example", _noon);

    private static string Decoded(string[] headers, string name)
    {
        var start = Array.FindIndex(headers, line => line.StartsWith(name, StringComparison.Ordinal));
        var lines = headers.Skip(start).TakeWhile((line, index) => index == 0 || line.StartsWith(' '));
        return string.Concat(lines.Select(line => Encoding.UTF8.GetString(Convert.FromBase64String(line.Split("?B?")[1].Replace("?=", "", StringComparison.Ordinal)))));
    }
}
