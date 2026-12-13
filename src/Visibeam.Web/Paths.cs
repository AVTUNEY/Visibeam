using Visibeam.Analytics.Lists;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Sites;

namespace Visibeam.Web;

public static class Paths
{
    public const string Home = "/";
    public const string Setup = "/setup";
    public const string SignIn = "/sign-in";
    public const string SignInCode = "/sign-in/code";
    public const string SignInSetup = "/sign-in/two-factor";
    public const string Provider = "/sign-in/provider";
    public const string ProviderAnswer = "/sign-in/answer";
    public const string SignOut = "/sign-out";
    public const string Appearance = "/appearance";
    public const string Language = "/language";
    public const string ReplayStage = "/replay-stage";
    public const string ReturnParameter = "to";
    public const string Editing = "/edit";
    public const string Forgotten = "/forgotten";
    public const string Password = "/password";
    public const string Account = "/settings";
    public const string SecondFactor = "/settings/two-factor";
    public const string Join = "/join";
    public const string Administration = "/admin";
    public const string AdministeredWorkspaces = "/admin/workspaces";
    public const string AdministeredSites = "/admin/sites";
    public const string InstallationSettings = "/admin/settings";
    public const string InstallationLog = "/admin/log";
    public const string TestConsole = "/dev/console";
    public const string InstallationLogExport = "/admin/log.csv";
    public const string Operations = "/admin/operations";

    public static string SignInWithProvider(string target) => $"{Provider}?{ReturnParameter}={Uri.EscapeDataString(target)}";

    public static string NewPassword(string token) => $"{Password}?key={Uri.EscapeDataString(token)}";

    public static string JoinWith(string code) => $"{Join}?code={Uri.EscapeDataString(code)}";

    public static string WorkspaceSettings(string slug) => $"/w/{slug}/settings";

    public static string WorkspaceLog(string slug) => $"/w/{slug}/log";

    public static string WorkspaceLogExport(string slug) => $"/w/{slug}/log.csv";

    public static string Plan(string slug) => $"/w/{slug}/plan";

    public static string ChoosePlan(string slug, string code) => $"{Plan(slug)}/choose?plan={Uri.EscapeDataString(code)}";

    public static string PretendPayment(string slug, string code) => $"{Plan(slug)}/pay?plan={Uri.EscapeDataString(code)}";

    public static string Branding(string slug) => $"/w/{slug}/brand";

    public static string BrandLogo(Guid version) => $"/brands/{version}/logo";

    public static string BrandStyle(Guid version) => $"/brands/{version}/accent.css";

    public static string VisitorData(string slug, Guid siteId) => $"{Settings(slug, siteId)}/visitors";

    public static string ExportVisitor(string slug, Guid siteId) => $"{VisitorData(slug, siteId)}/export";

    public static string Workspace(string slug) => $"/w/{slug}";

    public static string NewSite(string slug) => $"/w/{slug}/new-site";

    public static string Places(string slug, SiteKind kind) => kind switch
    {
        SiteKind.Link => $"/w/{slug}/links",
        SiteKind.Pixel => $"/w/{slug}/pixels",
        _ => Workspace(slug),
    };

    public static string NewTracked(string slug, SiteKind kind) => $"{Places(slug, kind)}/new";

    public static string Boards(string slug) => $"/w/{slug}/boards";

    public static string NewBoard(string slug) => $"{Boards(slug)}/new";

    public static string Board(string slug, Guid boardId) => $"{Boards(slug)}/{boardId}";

    public static string BoardShares(string slug, Guid boardId) => $"{Board(slug, boardId)}/shares";

    public static string Dashboard(string slug) => $"/w/{slug}/dashboard";

    public static string Edited(string path) => $"{path}{Editing}";

    public static string Overview(string slug, Guid siteId) => $"/w/{slug}/{siteId}";

    public static string Settings(string slug, Guid siteId) => $"{Overview(slug, siteId)}/settings";

    public static string Audiences(string slug, Guid siteId) => $"{Overview(slug, siteId)}/audiences";

    public static string Alerts(string slug, Guid siteId) => $"{Overview(slug, siteId)}/alerts";

    public static string Schedules(string slug, Guid siteId) => $"{Overview(slug, siteId)}/reports";

    public static string SchedulePreview(string slug, Guid siteId, Guid scheduleId) => $"{Schedules(slug, siteId)}/{scheduleId}/preview";

    public static string Unsubscribe(string token) => $"/unsubscribe/{token}";

    public static string Replays(string slug, Guid siteId) => $"{Overview(slug, siteId)}/replays";

    public static string Replay(string slug, Guid siteId, Guid visitId) => $"{Replays(slug, siteId)}/{visitId}";

    public static string ReplayContent(string slug, Guid siteId, Guid visitId) => $"{Replay(slug, siteId, visitId)}/content";

    public static string PageSnapshot(string slug, Guid siteId, string path, WidthClass width, DateTimeOffset takenAt) =>
        $"{Overview(slug, siteId)}/heatmaps/snapshot?path={Uri.EscapeDataString(path)}&width={(int)width}&at={takenAt.ToUnixTimeSeconds()}";

    public static string Icon(string slug, Guid siteId) => $"{Overview(slug, siteId)}/icon";

    public static string Share(string token) => $"/s/{token}";

    public static string EnterShare(string token) => $"{Share(token)}/enter";

    public static string Session(string slug, Guid siteId, Guid sessionId) => $"/w/{slug}/{siteId}/sessions/{sessionId}";

    public static string Issue(string slug, Guid siteId, Guid issueId) => $"/w/{slug}/{siteId}/errors/{issueId}";

    public static string SessionProperties(string slug, Guid siteId) => $"/w/{slug}/{siteId}/sessions/properties";

    public static string List(string slug, Guid siteId, ListKind kind) => $"/w/{slug}/{siteId}/lists/{Code(kind)}";

    public static string ExportAll(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/lists.zip";

    public static string ExportList(string slug, Guid siteId, ListKind kind) => $"/w/{slug}/{siteId}/export/lists/{Code(kind)}.csv";

    public static string ExportBreakdown(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/breakdown.csv";

    public static string ExportCampaigns(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/campaigns.csv";

    public static string ExportComparison(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/comparison.csv";

    public static string ExportEvents(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/events.csv";

    public static string ExportEventProperties(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/event-properties.csv";

    public static string ExportSessions(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/sessions.csv";

    public static string ExportVisitorProperties(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/visitor-properties.csv";

    public static string ExportRevenue(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/revenue.csv";

    public static string ExportBuyers(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/buyers.csv";

    public static string ExportAttribution(string slug, Guid siteId) => $"/w/{slug}/{siteId}/export/attribution.csv";

    public static string Code(ListKind kind) => kind.ToString().ToLowerInvariant();

    public static string Local(string? target) =>
        target is ['/', ..] && target is not ['/', '/' or '\\', ..] && !target.Any(char.IsControl) ? target : Home;
}
