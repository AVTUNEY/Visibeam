namespace Visibeam.Web.Mail;

public interface IMailSender
{
    bool IsConfigured { get; }

    Task SendAsync(MailMessage message, CancellationToken cancellationToken);
}
