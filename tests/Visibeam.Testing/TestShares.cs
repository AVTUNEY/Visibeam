using Visibeam.Domain.Sharing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Testing;

public sealed class TestShares(TestDatabase database)
{
    public static ShareDraft Everything { get; } = new()
    {
        Name = "Board meeting",
        AllowsFilters = true,
        ShowsNotes = true,
        Sections = Enum.GetValues<ShareSection>(),
    };

    public ShareService Service { get; } = new(database.Sessions, new(), TimeProvider.System);

    public ShareDirectory Directory { get; } = new(database.Web);

    public async Task<Share> CreateAsync(TestTenant tenant, ShareDraft? draft = null, SharedTarget? target = null)
    {
        var change = await Service.SaveAsync(tenant.Access, target ?? SharedTarget.Site(tenant.SiteId), null, draft ?? Everything, CancellationToken.None);
        return change.Share ?? throw new InvalidOperationException(change.Problem.ToString());
    }

    public async Task<WorkspaceAccess> OpenAsync(TestTenant tenant, ShareDraft? draft = null, SharedTarget? target = null) =>
        (await Directory.OpenAsync((await CreateAsync(tenant, draft, target)).Slug, null, CancellationToken.None))!.Access!;
}
