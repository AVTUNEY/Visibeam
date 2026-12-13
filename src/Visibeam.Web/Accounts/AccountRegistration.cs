using Microsoft.Extensions.DependencyInjection.Extensions;
using Visibeam.Web.Mail;

namespace Visibeam.Web.Accounts;

internal static class AccountRegistration
{
    public static void AddAccountPages(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(configuration.GetSection(MailOptions.Section).Get<MailOptions>() ?? new());
        services.TryAddSingleton<IMailSender, FolderMailSender>();
        services.AddSingleton<PasswordRecovery>();
        services.AddHostedService(static provider => provider.GetRequiredService<PasswordRecovery>());
    }
}
