namespace Visibeam.Web.Api.Contracts;

internal sealed record FunnelDraft(string Name, IReadOnlyList<Step> Steps, int WindowMinutes, bool IsStrict = false);
