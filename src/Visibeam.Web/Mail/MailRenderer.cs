using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Visibeam.Web.Mail;

public sealed class MailRenderer(IServiceScopeFactory scopes, ILoggerFactory loggers)
{
    public async Task<string> HtmlAsync(MailDocument document)
    {
        await using var scope = scopes.CreateAsyncScope();
        await using var renderer = new HtmlRenderer(scope.ServiceProvider, loggers);
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(MailBody.Document)] = document });
        return await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<MailBody>(parameters)).ToHtmlString());
    }

    public static string Text(MailDocument document)
    {
        var text = new StringBuilder();
        Block(text, [document.Title, document.Intro]);
        Block(text, [.. document.Figures.Select(static figure => Join($"{figure.Label}: {figure.Value}", figure.Change, figure.Before))]);
        Block(text, document.Story.Count == 0 ? [] : [.. document.StoryTitle is null ? Array.Empty<string>() : [document.StoryTitle], .. document.Story]);
        foreach (var list in document.Lists)
        {
            Block(text, [list.Title, .. list.Rows.Count == 0 ? [list.EmptyText] : list.Rows.Select(static row => Join($"- {row.Label}: {row.Value}", row.Share))]);
        }

        Block(text, [$"{document.Action.Text}: {document.Action.Url}"]);
        Block(text, [document.Reason, .. document.Unsubscribe.Url.Length == 0 ? Array.Empty<string>() : [$"{document.Unsubscribe.Text}: {document.Unsubscribe.Url}"]]);
        return text.ToString();
    }

    private static string Join(params string[] parts) => string.Join(", ", parts.Where(static part => part.Length > 0));

    private static void Block(StringBuilder text, IReadOnlyList<string> lines)
    {
        foreach (var line in lines)
        {
            text.Append(MailFile.SingleLine(line)).Append("\r\n");
        }

        text.Append(lines.Count == 0 ? "" : "\r\n");
    }
}
