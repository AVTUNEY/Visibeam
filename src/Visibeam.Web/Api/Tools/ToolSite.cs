using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Tools;

internal sealed record ToolSite(Guid Id, SiteKind Kind, string Name, string Domain, string Workspace);
