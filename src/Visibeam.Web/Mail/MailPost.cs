using System.Net.Mail;
using Microsoft.Extensions.Localization;
using Visibeam.Storage.Signals;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Mail;

public sealed class MailPost(IMailSender sender, MailRenderer renderer, SubscriptionService subscriptions, MailOptions options, IStringLocalizer<Text> text)
{
    public string Link(string path) => options.PublicUrl.TrimEnd('/') + path;

    public async Task<MailLink> UnsubscribeAsync(Subscription subscription, CancellationToken cancellationToken) =>
        new(text["Unsubscribe"], Link(Paths.Unsubscribe(await subscriptions.TokenAsync(subscription, cancellationToken))));

    public async Task<bool> SendAsync(SignalMember member, string id, string subject, MailDocument document, CancellationToken cancellationToken)
    {
        if (!MailAddress.TryCreate(member.Email, out var address))
        {
            return false;
        }

        await sender.SendAsync(
            new(
                $"{id}-{member.PersonId}",
                address.Address,
                member.Name,
                MailFile.SingleLine(subject),
                MailRenderer.Text(document),
                await renderer.HtmlAsync(document),
                document.Unsubscribe.Url),
            cancellationToken);
        return true;
    }
}
