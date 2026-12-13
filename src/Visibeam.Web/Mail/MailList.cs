namespace Visibeam.Web.Mail;

public sealed record MailList(string Title, string ValueHeader, string ShareHeader, string EmptyText, IReadOnlyList<MailRow> Rows);
