namespace Visibeam.Web.Api.Tools;

internal sealed record ToolSites(int Total, IReadOnlyList<ToolSite> Sites, IReadOnlyList<string> ClosedWorkspaces);
