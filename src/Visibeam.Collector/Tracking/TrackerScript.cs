using System.Security.Cryptography;
using System.Text;

namespace Visibeam.Collector.Tracking;

internal sealed record TrackerScript(byte[] Content, string EntityTag)
{
    private const string Resource = "tracker.js";
    private const string GlobalPlaceholder = "__GLOBAL__";
    private const string PathPlaceholder = "__PATH__";
    private const int TagLength = 16;

    public static TrackerScript Load(string globalName, string collectPath)
    {
        using var reader = new StreamReader(typeof(TrackerScript).Assembly.GetManifestResourceStream(Resource)!);
        var text = reader.ReadToEnd()
            .Replace(GlobalPlaceholder, globalName, StringComparison.Ordinal)
            .Replace(PathPlaceholder, collectPath, StringComparison.Ordinal);
        var content = Encoding.UTF8.GetBytes(text);
        return new(content, $"\"{Convert.ToHexStringLower(SHA256.HashData(content))[..TagLength]}\"");
    }
}
