namespace Visibeam.Web.Api.Contracts;

internal sealed record ChangedValue(IReadOnlyList<NamedValue> Values, string? Country, HeadlineNumbers Now, HeadlineNumbers Before);
