using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Errors;
using Visibeam.Components.Controls;
using Visibeam.Domain.Monitoring;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Errors;

public sealed class IssueNames(IStringLocalizer<Text> text)
{
    public static string Title(string name, string message) => message.Length == 0 ? name : $"{name}: {message}";

    public string Status(Issue issue) =>
        text[issue is { Status: IssueStatus.Unresolved, ReopenedAt: not null } ? "StatusReopened" : $"Status{issue.Status}"];

    public static IconName Icon(IssueStatus status) => status switch
    {
        IssueStatus.Resolved => IconName.Check,
        IssueStatus.Ignored => IconName.Minus,
        _ => IconName.Warning,
    };
}
