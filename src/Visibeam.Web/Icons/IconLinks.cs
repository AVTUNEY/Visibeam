using System.Net;
using System.Text.RegularExpressions;

namespace Visibeam.Web.Icons;

internal static partial class IconLinks
{
    private const int MatchLimitMilliseconds = 200;

    public static IEnumerable<Uri> Find(string page, Uri address)
    {
        foreach (var tag in LinkTag().Matches(page).Select(static match => match.Value))
        {
            var relation = Relation().Match(tag).Groups["value"].Value;
            var target = WebUtility.HtmlDecode(Target().Match(tag).Groups["value"].Value);
            if (relation.Contains("icon", StringComparison.OrdinalIgnoreCase) && target.Length > 0 && Uri.TryCreate(address, target, out var icon))
            {
                yield return icon;
            }
        }
    }

    [GeneratedRegex("<link\\s[^>]{1,2000}>", RegexOptions.IgnoreCase, MatchLimitMilliseconds)]
    private static partial Regex LinkTag();

    [GeneratedRegex("\\srel\\s*=\\s*[\"']?(?<value>[^\"'>]{1,100})", RegexOptions.IgnoreCase, MatchLimitMilliseconds)]
    private static partial Regex Relation();

    [GeneratedRegex("\\shref\\s*=\\s*(\"(?<value>[^\"]*)\"|'(?<value>[^']*)'|(?<value>[^\\s>\"']+))", RegexOptions.IgnoreCase, MatchLimitMilliseconds)]
    private static partial Regex Target();
}
