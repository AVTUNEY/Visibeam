namespace Visibeam.Web.Api;

public sealed record MeAnswer(string Person, MeKey Key, IReadOnlyList<MeWorkspace> Workspaces);
