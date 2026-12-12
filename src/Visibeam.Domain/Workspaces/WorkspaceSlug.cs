using System.Globalization;
using System.Text;

namespace Visibeam.Domain.Workspaces;

public static class WorkspaceSlug
{
    private const int MaxLength = 40;
    private const string Fallback = "workspace";

    public static string From(string name)
    {
        var slug = new StringBuilder();
        foreach (var character in name.Normalize(NormalizationForm.FormD))
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                slug.Append(char.ToLowerInvariant(character));
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark && slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }

        var text = slug.ToString().Trim('-');
        return text.Length == 0 ? Fallback : text[..Math.Min(text.Length, MaxLength)].Trim('-');
    }
}
