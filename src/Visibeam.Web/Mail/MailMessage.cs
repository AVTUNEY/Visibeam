namespace Visibeam.Web.Mail;

public sealed record MailMessage(string Id, string To, string ToName, string Subject, string Text, string Html, string UnsubscribeUrl, string? FromName = null);
