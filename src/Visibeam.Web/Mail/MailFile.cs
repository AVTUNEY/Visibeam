using System.Globalization;
using System.Text;

namespace Visibeam.Web.Mail;

internal static class MailFile
{
    private const int LongestEncodedBytes = 42;
    private const int BodyLine = 76;
    private const string NewLine = "\r\n";
    private const string Boundary = "=_parts_of_the_message";

    public static string Write(MailMessage message, string fromName, string from, DateTimeOffset sentAt)
    {
        var host = from[(from.LastIndexOf('@') + 1)..];
        string[] lines =
        [
            $"From: {Address(fromName, from)}",
            $"To: {Address(message.ToName, message.To)}",
            $"Subject: {Encoded(message.Subject)}",
            $"Date: {sentAt.ToString("ddd, dd MMM yyyy HH:mm:ss +0000", CultureInfo.InvariantCulture)}",
            $"Message-ID: <{Plain(message.Id)}@{Plain(host)}>",
            .. Unsubscribing(message.UnsubscribeUrl),
            "MIME-Version: 1.0",
            $"Content-Type: multipart/alternative; boundary=\"{Boundary}\"",
            "",
            .. Part("text/plain", message.Text),
            .. Part("text/html", message.Html),
            $"--{Boundary}--",
            "",
        ];
        return string.Join(NewLine, lines);
    }

    public static string SingleLine(string value)
    {
        var line = string.Concat(value.Select(static character => char.IsControl(character) || char.IsSeparator(character) ? ' ' : character));
        return string.Join(' ', line.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string[] Unsubscribing(string url) =>
        url.Length == 0 ? [] : [$"List-Unsubscribe: <{Plain(url)}>", "List-Unsubscribe-Post: List-Unsubscribe=One-Click"];

    private static IEnumerable<string> Part(string type, string body) =>
    [
        $"--{Boundary}",
        $"Content-Type: {type}; charset=utf-8",
        "Content-Transfer-Encoding: base64",
        "",
        .. Convert.ToBase64String(Encoding.UTF8.GetBytes(body)).Chunk(BodyLine).Select(static line => new string(line)),
        "",
    ];

    private static string Address(string name, string address) => $"{Encoded(name)} <{Plain(address)}>";

    private static string Plain(string value) => string.Concat(value.Where(static character => character is > ' ' and <= '~' and not '<' and not '>'));

    private static string Encoded(string value)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        var size = 0;
        foreach (var rune in SingleLine(value).EnumerateRunes())
        {
            if (size + rune.Utf8SequenceLength > LongestEncodedBytes)
            {
                words.Add(Word(word));
                word.Clear();
                size = 0;
            }

            word.Append(rune.ToString());
            size += rune.Utf8SequenceLength;
        }

        words.Add(Word(word));
        return string.Join($"{NewLine} ", words);
    }

    private static string Word(StringBuilder text) => $"=?utf-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(text.ToString()))}?=";
}
