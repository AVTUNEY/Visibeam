using System.Globalization;
using System.Net;
using System.Threading.Channels;
using Microsoft.Extensions.Localization;
using Visibeam.Domain.Branding;
using Visibeam.Storage.Accounts;
using Visibeam.Web.Hosting;
using Visibeam.Web.Mail;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Accounts;

public sealed partial class PasswordRecovery(
    PasswordLinks links, IMailSender mail, MailOptions options, BrandingOptions branding, IStringLocalizer<Text> text, ILogger<PasswordRecovery> logger) : BackgroundService
{
    private const int MostWaiting = 200;

    private readonly Channel<(string Email, string Language)> _requests =
        Channel.CreateBounded<(string, string)>(new BoundedChannelOptions(MostWaiting) { FullMode = BoundedChannelFullMode.DropWrite });

    public bool IsAvailable => mail.IsConfigured && Uri.TryCreate(options.PublicUrl, UriKind.Absolute, out _);

    public void Request(string email) => _requests.Writer.TryWrite((email, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var (email, language) in _requests.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                if (IsAvailable && await links.RecoverAsync(email, stoppingToken) is { } link)
                {
                    await mail.SendAsync(Compose(link, language), stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                RecoveryFailed(exception);
            }
        }
    }

    private MailMessage Compose(RecoveryLink link, string language)
    {
        CultureInfo.CurrentUICulture = Languages.All.FirstOrDefault(culture => culture.Name == (link.Culture ?? language)) ?? Languages.All[0];
        var address = options.PublicUrl.TrimEnd('/') + Paths.NewPassword(link.Token);
        var subject = text["RecoveryMailSubject", branding.ProductName].Value;
        var intro = text["RecoveryMailIntro", link.Name].Value;
        var ending = text["RecoveryMailIgnore"].Value;
        var html = $"<!DOCTYPE html><html lang=\"{CultureInfo.CurrentUICulture.Name}\"><body><p>{WebUtility.HtmlEncode(intro)}</p>"
            + $"<p><a href=\"{WebUtility.HtmlEncode(address)}\">{WebUtility.HtmlEncode(text["ChooseNewPassword"])}</a></p><p>{WebUtility.HtmlEncode(ending)}</p></body></html>";
        return new($"recovery-{Guid.CreateVersion7():N}", link.Email, link.Name, subject, $"{intro}\r\n\r\n{address}\r\n\r\n{ending}\r\n", html, "");
    }

    [LoggerMessage(3051, LogLevel.Error, "A message with a link for a new password could not be sent.")]
    private partial void RecoveryFailed(Exception exception);
}
