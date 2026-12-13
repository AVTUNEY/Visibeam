using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Branding;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Branding;

public sealed class WorkspaceBrands(WebDataSource database, TenantSessions sessions)
{
    public async Task<Brand?> OfAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        await using var session = await OpenAsync(workspaceId, cancellationToken);
        var row = await session.Configuration.Brands.AsNoTracking()
            .Join(
                session.Configuration.Workspaces,
                static brand => brand.WorkspaceId,
                static workspace => workspace.Id,
                static (brand, workspace) => new
                {
                    brand.Version,
                    workspace.Name,
                    HasLogo = brand.LogoType != null,
                    brand.Accent,
                    brand.Domain,
                    brand.DomainVerifiedAt,
                    brand.UsesDomain,
                })
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null || !await IsInPlanAsync(session, cancellationToken))
        {
            return null;
        }

        var accent = RgbColor.Parse(row.Accent) is { } colour ? AccentShades.From(colour) : null;
        return new(row.Version, row.Name, row.HasLogo, accent, row.UsesDomain && row.DomainVerifiedAt is not null ? row.Domain : null);
    }

    public async Task<Brand?> ForVersionAsync(Guid version, CancellationToken cancellationToken) =>
        await FindAsync("select find_brand($1)", version, cancellationToken) is { } workspaceId ? await OfAsync(workspaceId, cancellationToken) : null;

    public async Task<Brand?> ForHostAsync(string host, CancellationToken cancellationToken) =>
        await FindAsync("select find_domain($1)", host.ToLowerInvariant(), cancellationToken) is { } workspaceId ? await OfAsync(workspaceId, cancellationToken) : null;

    public async Task<BrandLogo?> LogoAsync(Guid version, CancellationToken cancellationToken)
    {
        if (await FindAsync("select find_brand($1)", version, cancellationToken) is not { } workspaceId)
        {
            return null;
        }

        await using var session = await OpenAsync(workspaceId, cancellationToken);
        var brand = await session.Configuration.Brands.AsNoTracking().SingleOrDefaultAsync(item => item.Version == version, cancellationToken);
        return brand is { Logo: { } content, LogoType: { } type } && await IsInPlanAsync(session, cancellationToken) ? new(content, type) : null;
    }

    internal static async Task<bool> IsInPlanAsync(TenantSession session, CancellationToken cancellationToken) =>
        (await PlanLimits.ReadAsync(session, cancellationToken)).Plan.Features.Contains(PlanFeature.WhiteLabel);

    private Task<TenantSession> OpenAsync(Guid workspaceId, CancellationToken cancellationToken) =>
        sessions.OpenAsync(new(workspaceId, "", "", WorkspaceRole.Viewer), cancellationToken);

    private async Task<Guid?> FindAsync(string sql, object value, CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand(sql);
        command.Parameters.Add(new() { Value = value });
        return await command.ExecuteScalarAsync(cancellationToken) as Guid?;
    }
}
