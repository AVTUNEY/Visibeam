using Visibeam.Domain.Sharing;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Features.Shares;

public sealed record ShareSubject(WorkspaceAccess Access, SharedTarget Target, string Name, string ZoneId, string Page)
{
    private const string Fragment = "#shares";

    public bool IsSite => Target.Kind == SharedKind.Site;

    public string ListUrl => Page + Fragment;

    public string EditUrl(string share) => $"{Page}?share={share}{Fragment}";
}
