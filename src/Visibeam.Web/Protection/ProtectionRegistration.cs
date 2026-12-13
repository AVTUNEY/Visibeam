using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Visibeam.Storage.Protection;

namespace Visibeam.Web.Protection;

internal static class ProtectionRegistration
{
    private const string ApplicationName = "dashboard";

    public static void AddProtection(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(ProtectionOptions.Section).Get<ProtectionOptions>() ?? new();
        if (options.HasSecret && options.Secret.Length < ProtectionOptions.ShortestSecret)
        {
            throw new InvalidOperationException($"{ProtectionOptions.Section}:{nameof(ProtectionOptions.Secret)} needs at least {ProtectionOptions.ShortestSecret} characters.");
        }

        services.AddSingleton(options);
        services.AddSingleton<KeyRingStore>();
        services.AddSingleton<ISecretProtector, SecretProtector>();
        services.AddDataProtection().SetApplicationName(ApplicationName);
        services.AddOptions<KeyManagementOptions>().Configure<KeyRingStore>((ring, store) =>
        {
            ring.XmlRepository = store;
            ring.XmlEncryptor = options.HasSecret ? new KeyRingEncryptor(new(options)) : null;
        });
    }
}
