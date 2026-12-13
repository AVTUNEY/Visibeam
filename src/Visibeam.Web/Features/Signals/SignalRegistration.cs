using Visibeam.Web.Features.Alerts;
using Visibeam.Web.Features.Schedules;
using Visibeam.Web.Mail;

namespace Visibeam.Web.Features.Signals;

internal static class SignalRegistration
{
    public static void AddSignals(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(configuration.GetSection(MailOptions.Section).Get<MailOptions>() ?? new());
        services.AddSingleton(configuration.GetSection(SignalOptions.Section).Get<SignalOptions>() ?? new());
        services.AddSingleton<IMailSender, FolderMailSender>();
        services.AddSingleton<MailRenderer>();
        services.AddSingleton<MailPost>();
        services.AddSingleton<AlertChecker>();
        services.AddSingleton<AlertMailer>();
        services.AddSingleton<SummaryLoader>();
        services.AddSingleton<SummaryComposer>();
        services.AddSingleton<ReportSender>();
        services.AddSingleton<SignalRun>();
        services.AddHostedService<SignalWatcher>();
        services.AddScoped<AlertsLoader>();
        services.AddScoped<AlertPreviewer>();
        services.AddScoped<SchedulesLoader>();
    }
}
