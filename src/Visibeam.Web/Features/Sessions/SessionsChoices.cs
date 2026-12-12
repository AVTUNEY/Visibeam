using System.Globalization;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Sessions;

public sealed class SessionsChoices(ReportAddress address)
{
    public const string FindKey = "find";
    public const string PageKey = "page";

    private const int LastPage = 100_000;

    public string Find => address.Choice(FindKey)?.Trim() ?? "";

    public int Page => int.TryParse(address.Choice(PageKey), CultureInfo.InvariantCulture, out var page) ? Math.Clamp(page, 1, LastPage) : 1;

    public string UrlOf(int page) => address.Choose(PageKey, page <= 1 ? null : page.ToString(CultureInfo.InvariantCulture)).Url;

    public string UrlOfSearch(string? text) => address.Choose(PageKey, null).Choose(FindKey, text?.Trim()).Url;
}
