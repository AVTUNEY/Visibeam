using Visibeam.Domain.Branding;

namespace Visibeam.Web.Mail;

internal sealed class FolderMailSender(MailOptions options, BrandingOptions branding, IHostEnvironment host, TimeProvider clock) : IMailSender
{
    private const string Extension = ".eml";
    private const string Unfinished = ".part";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Folder);

    public async Task SendAsync(MailMessage message, CancellationToken cancellationToken)
    {
        if (options.Folder is not { Length: > 0 } folder)
        {
            throw new InvalidOperationException("No folder for mail is configured.");
        }

        var directory = Directory.CreateDirectory(Path.Combine(host.ContentRootPath, folder));
        var target = Path.Combine(directory.FullName, FileName(message.Id) + Extension);
        await File.WriteAllTextAsync(target + Unfinished, MailFile.Write(message, message.FromName ?? branding.ProductName, options.From, clock.GetUtcNow()), cancellationToken);
        File.Move(target + Unfinished, target, overwrite: true);
    }

    private static string FileName(string id) => string.Concat(id.Where(static character => char.IsAsciiLetterOrDigit(character) || character is '-'));
}
