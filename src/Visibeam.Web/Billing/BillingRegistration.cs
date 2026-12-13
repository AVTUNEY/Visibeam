using Visibeam.Domain.Plans;
using Visibeam.Web.Features.Plans;

namespace Visibeam.Web.Billing;

internal static class BillingRegistration
{
    public static void AddPlans(this IServiceCollection services, IConfiguration configuration)
    {
        var billing = configuration.GetSection(BillingOptions.Section).Get<BillingOptions>() ?? new();
        services.AddSingleton(new PlanCatalogue(configuration.GetSection(PlansOptions.Section).Get<PlansOptions>() ?? new()));
        services.AddSingleton<PlanWords>();
        services.AddSingleton<UsageNotifier>();
        switch (billing.Provider)
        {
            case "":
                services.AddSingleton<IBilling, NoBilling>();
                break;
            case BillingOptions.Local:
                services.AddSingleton<IBilling, LocalBilling>();
                break;
            default:
                throw new InvalidOperationException($"{BillingOptions.Section}:{nameof(BillingOptions.Provider)} names {billing.Provider}, which is not known.");
        }
    }
}
