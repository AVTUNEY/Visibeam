namespace Visibeam.Web.Mail;

public sealed record MailLink(string Text, string Url)
{
    public static MailLink None { get; } = new("", "");
}
