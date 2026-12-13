namespace Visibeam.Web.Mail;

public sealed class MailOptions
{
    public const string Section = "Mail";

    public string? Folder { get; set; }

    public string From { get; set; } = "reports@localhost";

    public string PublicUrl { get; set; } = "";
}
