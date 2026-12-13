using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Branding;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Branding;

public sealed class BrandingService(TenantSessions sessions, IDomainRecords records, TimeProvider clock)
{
    private const string DomainIndex = "workspace_brands_domain";

    public async Task<BrandSettings?> ReadAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        if (!access.Allows(WorkspaceRight.ManageBranding))
        {
            return null;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var isInPlan = await WorkspaceBrands.IsInPlanAsync(session, cancellationToken);
        return await session.Configuration.Brands.AsNoTracking().SingleOrDefaultAsync(cancellationToken) is { } brand
            ? new(
                brand.Version, isInPlan, brand.Logo is not null, RgbColor.Parse(brand.Accent), brand.Domain, brand.DomainToken, brand.DomainVerifiedAt, brand.UsesDomain)
            : new(null, isInPlan, false, null, null, null, null, false);
    }

    public Task<BrandProblem> ChangeLogoAsync(WorkspaceAccess access, byte[]? file, CancellationToken cancellationToken)
    {
        var image = file is null ? null : LogoImage.Read(file);
        return file is not null && image is null
            ? Task.FromResult(BrandProblem.InvalidLogo)
            : ChangeAsync(access, brand => (brand.Logo, brand.LogoType) = (image?.Content, image?.ContentType), "logo", cancellationToken);
    }

    public Task<BrandProblem> ChangeAccentAsync(WorkspaceAccess access, string? accent, CancellationToken cancellationToken)
    {
        var colour = RgbColor.Parse(accent);
        return accent is not null && colour is null
            ? Task.FromResult(BrandProblem.InvalidAccent)
            : ChangeAsync(access, brand => brand.Accent = colour?.ToString(), colour?.ToString() ?? "", cancellationToken);
    }

    public Task<BrandProblem> ChangeDomainAsync(WorkspaceAccess access, string? domain, CancellationToken cancellationToken)
    {
        var name = string.IsNullOrWhiteSpace(domain) ? null : BrandDomain.Normalize(domain);
        return name is null && !string.IsNullOrWhiteSpace(domain)
            ? Task.FromResult(BrandProblem.InvalidDomain)
            : ChangeAsync(
                access,
                brand =>
                {
                    if (brand.Domain != name)
                    {
                        (brand.Domain, brand.DomainToken, brand.DomainVerifiedAt, brand.UsesDomain) = (name, NewToken(), null, false);
                    }
                },
                name ?? "",
                cancellationToken);
    }

    public Task<BrandProblem> UseDomainAsync(WorkspaceAccess access, bool isUsed, CancellationToken cancellationToken) =>
        ChangeAsync(access, brand => brand.UsesDomain = isUsed && brand.DomainVerifiedAt is not null, isUsed ? "links" : "", cancellationToken);

    public async Task<BrandProblem> VerifyDomainAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        if (await ReadAsync(access, cancellationToken) is not { } settings)
        {
            return BrandProblem.NotAllowed;
        }

        if (settings is not { Domain: { } domain, DomainToken: { } token })
        {
            return BrandProblem.InvalidDomain;
        }

        if (await records.TextAsync(BrandDomain.RecordName(domain), cancellationToken) is not { } found)
        {
            return BrandProblem.LookupFailed;
        }

        return !found.Contains(BrandDomain.RecordValue(token))
            ? BrandProblem.RecordMissing
            : await ChangeAsync(
                access,
                brand => brand.DomainVerifiedAt = brand.Domain == domain && brand.DomainToken == token ? clock.GetUtcNow() : brand.DomainVerifiedAt,
                domain,
                cancellationToken,
                AuditAction.DomainVerified);
    }

    private static string NewToken() => AccessTokens.CreateCode();

    private async Task<BrandProblem> ChangeAsync(
        WorkspaceAccess access,
        Action<WorkspaceBrand> change,
        string detail,
        CancellationToken cancellationToken,
        AuditAction action = AuditAction.BrandingChanged)
    {
        if (!access.Allows(WorkspaceRight.ManageBranding))
        {
            return BrandProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (!await WorkspaceBrands.IsInPlanAsync(session, cancellationToken))
        {
            return BrandProblem.NotInPlan;
        }

        var now = clock.GetUtcNow();
        if (await session.Configuration.Brands.SingleOrDefaultAsync(cancellationToken) is not { } brand)
        {
            brand = new() { WorkspaceId = access.WorkspaceId, DomainToken = NewToken() };
            session.Configuration.Add(brand);
        }

        change(brand);
        (brand.Version, brand.ChangedAt) = (Guid.NewGuid(), now);
        session.Record(now, new(action, null, null, detail));
        try
        {
            await session.CommitAsync(cancellationToken);
            return BrandProblem.None;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { ConstraintName: DomainIndex })
        {
            return BrandProblem.DomainTaken;
        }
    }
}
