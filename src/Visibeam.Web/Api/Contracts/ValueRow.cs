namespace Visibeam.Web.Api.Contracts;

internal sealed record ValueRow(IReadOnlyList<NamedValue> Values, string? Country, HeadlineNumbers Numbers);
