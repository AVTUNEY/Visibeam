using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Replays;

public sealed class ReplayChoices(ReportAddress address)
{
    public const string ViewKey = "view";
    public const string FindKey = "find";
    public const string LengthKey = "length";
    public const string MomentKey = "t";
    public const int RowsPerPage = 25;

    private const string Saved = "saved";

    private static readonly DateTimeOffset _beginning = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static IReadOnlyList<int> Lengths { get; } = [0, 10, 30, 60, 300];

    public bool IsSaved => address.Choice(ViewKey) == Saved;

    public string Find => address.Choice(FindKey)?.Trim() ?? "";

    public int LeastSeconds => int.TryParse(address.Choice(LengthKey), out var seconds) && Lengths.Contains(seconds) ? seconds : 0;

    public bool HasSearch => Find.Length > 0 || LeastSeconds > 0;

    public int StartSecond => address.PageChoice(MomentKey) is > 1 and var second ? second : 0;

    public int Page => address.PageChoice(TableChoices.PageKey);

    public ReportAddress OfView(bool isSaved) => FromStart.Choose(ViewKey, isSaved ? Saved : null);

    public ReportAddress OfSearch(string? text) => FromStart.Choose(FindKey, text?.Trim());

    public ReportAddress OfLength(string? seconds) => FromStart.Choose(LengthKey, seconds == "0" ? null : seconds);

    public ReportScope Scope(ReportRequest request) =>
        IsSaved ? request.Scope with { Range = new(_beginning, request.Now.AddDays(1)) } : request.Scope;

    private ReportAddress FromStart => address.Choose(TableChoices.PageKey, null);
}
