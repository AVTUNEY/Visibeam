using Visibeam.Storage.Branding;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Mail;

namespace Visibeam.Web.Brands;

public sealed class BrandedMail(WorkspaceBrands brands, MailOptions options)
{
    public async Task<MailDocument> ApplyAsync(WorkspaceAccess access, MailDocument document, CancellationToken cancellationToken)
    {
        if (await brands.OfAsync(access.WorkspaceId, cancellationToken) is not { } brand)
        {
            return document;
        }

        var installation = options.PublicUrl.TrimEnd('/');
        var address = brand.Domain is { } domain ? $"https://{domain}" : installation;
        return document with
        {
            Brand = new(brand.Name, brand.HasLogo ? address + Paths.BrandLogo(brand.Version) : null, brand.Accent?.Light, address),
            Action = Move(document.Action, installation, address),
            Unsubscribe = Move(document.Unsubscribe, installation, address),
        };
    }

    private static MailLink Move(MailLink link, string from, string to) =>
        from.Length > 0 && link.Url.StartsWith($"{from}/", StringComparison.Ordinal) ? link with { Url = to + link.Url[from.Length..] } : link;
}
