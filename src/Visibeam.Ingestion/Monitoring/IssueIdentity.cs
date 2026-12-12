using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Visibeam.Domain.Monitoring;

namespace Visibeam.Ingestion.Monitoring;

internal static partial class IssueIdentity
{
    private const char Separator = '\u001f';
    private const string Version = "1";
    private const int ComparedFrames = 8;
    private const int ShortestReadableName = 3;
    private const int IdLength = 16;
    private const int TimeLimit = 250;

    public static Guid Create(Guid siteId, string name, string message, IReadOnlyList<ErrorFrame> frames, IReadOnlyList<string> fingerprint)
    {
        var text = new StringBuilder(Version).Append(Separator).Append(siteId).Append(Separator);
        if (fingerprint.Count > 0)
        {
            text.Append("own").Append(Separator).AppendJoin(Separator, fingerprint);
        }
        else if (frames.Count > 0)
        {
            AppendFrames(text.Append("stack").Append(Separator).Append(name), frames);
        }
        else
        {
            text.Append("message").Append(Separator).Append(name).Append(Separator).Append(Variable().Replace(message, "*"));
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()));
        return new(hash.AsSpan(0, IdLength), bigEndian: true);
    }

    private static void AppendFrames(StringBuilder text, IReadOnlyList<ErrorFrame> frames)
    {
        for (var index = 0; index < Math.Min(frames.Count, ComparedFrames); index++)
        {
            var frame = frames[index];
            var function = ShortName(frame.Function);
            text.Append(Separator).Append(FileName(frame.File)).Append(Separator).Append(function);
            if (function.Length < ShortestReadableName)
            {
                text.Append(Separator).Append(frame.Line).Append(Separator).Append(frame.Column);
            }
        }
    }

    private static string ShortName(string? function)
    {
        var name = (function ?? "").AsSpan();
        var alias = name.IndexOf(" [");
        name = alias > 0 ? name[..alias] : name;
        return name[(name.LastIndexOfAny('.', ' ', '/') + 1)..].ToString();
    }

    private static string FileName(string file)
    {
        var end = file.AsSpan().IndexOfAny('?', '#');
        return ContentHash().Replace(end < 0 ? file : file[..end], "");
    }

    [GeneratedRegex("""[0-9a-f]{8}-[0-9a-f-]{27}|"[^"]{0,500}"|'[^']{0,500}'|`[^`]{0,500}`|0x[0-9a-f]+|\d+""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeLimit)]
    private static partial Regex Variable();

    [GeneratedRegex("""[.\-_](?=[A-Za-z]{0,32}\d)[0-9A-Za-z]{8,32}(?=\.)""", RegexOptions.None, TimeLimit)]
    private static partial Regex ContentHash();
}
