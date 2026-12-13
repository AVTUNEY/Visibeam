namespace Visibeam.Web.Accounts;

internal static class AccountRegistration
{
    public static void AddAccountPages(this IServiceCollection services)
    {
        services.AddSingleton<PasswordRecovery>();
        services.AddHostedService(static provider => provider.GetRequiredService<PasswordRecovery>());
    }
}
