namespace Visibeam.Web.Mail;

public sealed record MailDocument(string Language, string Title, string Intro, MailLink Action, string Reason, MailLink Unsubscribe)
{
    public MailBrand? Brand { get; init; }

    public IReadOnlyList<MailFigure> Figures { get; init; } = [];

    public string? StoryTitle { get; init; }

    public IReadOnlyList<string> Story { get; init; } = [];

    public IReadOnlyList<MailList> Lists { get; init; } = [];
}
