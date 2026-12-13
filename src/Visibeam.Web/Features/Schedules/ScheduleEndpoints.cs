using System.Globalization;
using System.Text;
using Microsoft.Extensions.Localization;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Sites;
using Visibeam.Web.Accounts;
using Visibeam.Web.Brands;
using Visibeam.Web.Features.Signals;
using Visibeam.Web.Mail;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Schedules;

internal static class ScheduleEndpoints
{
    private const string TextFormat = "text";
    private const string OneClick = "List-Unsubscribe";

    public static void MapSchedules(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/w/{slug}/{siteId:guid}/reports/{scheduleId:guid}/preview", PreviewAsync).RequireAuthorization();
        routes.MapPost("/unsubscribe/{token}", UnsubscribeAsync).WithOrder(-1).DisableAntiforgery();
    }

    private static async Task<IResult> PreviewAsync(
        HttpContext http,
        string slug,
        Guid siteId,
        Guid scheduleId,
        string? language,
        string? format,
        WorkspaceDirectory workspaces,
        SiteService sites,
        ReportScheduleService schedules,
        SummaryLoader loader,
        SummaryComposer composer,
        MailRenderer renderer,
        BrandedMail branded,
        IStringLocalizer<Text> text,
        TimeProvider clock)
    {
        var cancellationToken = http.RequestAborted;
        if (http.User.PersonId() is not { } personId
            || await workspaces.FindAsync(personId, slug, cancellationToken) is not { CanManageSites: true } access
            || await sites.FindAsync(access, siteId, cancellationToken) is not { } site
            || await schedules.FindAsync(access, siteId, scheduleId, cancellationToken) is not { } schedule)
        {
            return Results.NotFound();
        }

        var data = await loader.LoadAsync(access, site, schedule, clock.GetUtcNow(), cancellationToken);
        return await CultureScope.RunAsync(language ?? CultureInfo.CurrentUICulture.Name, async () =>
        {
            var document = await branded.ApplyAsync(access, composer.Compose(access, site, schedule.Rhythm, data, new(text["Unsubscribe"], "#")), cancellationToken);
            return format == TextFormat
                ? Results.Text(MailRenderer.Text(document), "text/plain", Encoding.UTF8)
                : Results.Text(await renderer.HtmlAsync(document), "text/html", Encoding.UTF8);
        });
    }

    private static async Task<IResult> UnsubscribeAsync(HttpContext http, string token, SubscriptionService subscriptions)
    {
        if (!await subscriptions.EndAsync(token, http.RequestAborted))
        {
            return Results.NotFound();
        }

        var isOneClick = http.Request.HasFormContentType && (await http.Request.ReadFormAsync(http.RequestAborted)).ContainsKey(OneClick);
        return isOneClick ? Results.Ok() : Results.LocalRedirect(Paths.Unsubscribe(token), permanent: false, preserveMethod: false);
    }
}
