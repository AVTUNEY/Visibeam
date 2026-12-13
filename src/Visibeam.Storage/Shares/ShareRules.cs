using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sharing;

namespace Visibeam.Storage.Shares;

public static class ShareRules
{
    public const int LongestName = 100;
    public const int ShortestPassword = 8;
    public const int LongestPassword = 200;

    internal const int MostShares = 50;

    private const int MostProperties = 200;

    internal static ShareProblem Check(SharedKind kind, ShareDraft draft) =>
        draft.Name.Trim().Length is 0 or > LongestName ? ShareProblem.NameRequired
        : !string.IsNullOrWhiteSpace(draft.Slug) && ShareToken.Normalize(draft.Slug) is null ? ShareProblem.InvalidSlug
        : draft.Password is { Length: > 0 and < ShortestPassword or > LongestPassword } ? ShareProblem.PasswordTooShort
        : (kind == SharedKind.Site && draft.Sections.Count == 0) || !draft.Sections.All(Enum.IsDefined) ? ShareProblem.SectionRequired
        : draft.FrameOrigins.Count > FrameOrigin.Most || draft.FrameOrigins.Any(static origin => FrameOrigin.Normalize(origin) is null) ? ShareProblem.InvalidFrameOrigin
        : ShareProblem.None;

    internal static string[] Sections(SharedKind kind, ShareDraft draft) => kind != SharedKind.Site ? [] : [.. draft.Sections.Distinct().Order().Select(static section => section.ToString())];

    internal static string[] Properties(ShareDraft draft) =>
        [.. draft.Properties.Where(static key => key.Length is > 0 and <= FieldLengths.PropertyKey).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).Take(MostProperties)];

    internal static string[] FrameOrigins(ShareDraft draft) => [.. draft.FrameOrigins.Select(FrameOrigin.Normalize).OfType<string>().Distinct(StringComparer.Ordinal)];

    internal static string? Range(ShareDraft draft) => RangeSelection.Parse(draft.Range)?.Code;
}
