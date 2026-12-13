using System.Collections.Concurrent;
using Visibeam.Web.Mail;

namespace Visibeam.Web.Tests.Signals;

internal sealed class KeptMail : IMailSender
{
    private readonly ConcurrentQueue<MailMessage> _messages = new();

    public bool IsConfigured { get; set; } = true;

    public bool IsBroken { get; set; }

    public IEnumerable<MailMessage> To(string address) => _messages.Where(message => message.To == address);

    public Task SendAsync(MailMessage message, CancellationToken cancellationToken)
    {
        if (IsBroken)
        {
            throw new IOException("The folder is full.");
        }

        _messages.Enqueue(message);
        return Task.CompletedTask;
    }
}
