using System.Net.Mail;
using Microsoft.Extensions.Localization;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Brands;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Mail;

public sealed class MailPost(IMailSender sender, MailRenderer renderer, SubscriptionService subscriptions, MailOptions options, BrandedMail branded, IStringLocalizer<Text> text)
{
    public string Link(string path) => options.PublicUrl.TrimEnd('/') + path;

    public async Task<MailLink> UnsubscribeAsync(Subscription subscription, CancellationToken cancellationToken) =>
        new(text["Unsubscribe"], Link(Paths.Unsubscribe(await subscriptions.TokenAsync(subscription, cancellationToken))));

    public async Task<bool> SendAsync(
        WorkspaceAccess access, SignalMember member, string id, string subject, MailDocument plain, CancellationToken cancellationToken)
    {
        if (!MailAddress.TryCreate(member.Email, out var address))
        {
            return false;
        }

        var document = await branded.ApplyAsync(access, plain, cancellationToken);
        await sender.SendAsync(
            new(
                $"{id}-{member.PersonId}",
                address.Address,
                member.Name,
                MailFile.SingleLine(subject),
                MailRenderer.Text(document),
                await renderer.HtmlAsync(document),
                document.Unsubscribe.Url,
                document.Brand?.Name),
            cancellationToken);
        return true;
    }
}
