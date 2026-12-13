using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Visibeam.Domain.Networks;
using Visibeam.Ingestion.Enrichment;
using Visibeam.Ingestion.Identity;
using Visibeam.Ingestion.Monitoring;
using Visibeam.Ingestion.Payloads;
using Visibeam.Ingestion.Queueing;
using Visibeam.Ingestion.Recording;
using Visibeam.Ingestion.Reporting;
using Visibeam.Ingestion.Sites;
using Visibeam.Ingestion.Spooling;

namespace Visibeam.Ingestion;

public static class IngestionRegistration
{
    private const int ShortestSecret = 32;

    public static IServiceCollection AddIngestion(this IServiceCollection services, CollectionOptions options)
    {
        if (options.Secret.Length < ShortestSecret)
        {
            throw new InvalidOperationException(
                $"{CollectionOptions.Section}:{nameof(CollectionOptions.Secret)} must have at least {ShortestSecret} characters.");
        }

        var secret = SHA256.HashData(Encoding.UTF8.GetBytes(options.Secret));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(options);
        services.AddSingleton(new SessionKeyFactory(secret, options.SaltRotation, options.AllowClientSalt));
        services.AddSingleton(new ClientAddressResolver(new NetworkList(PrivateNetworks.OrChosen(options.TrustedProxies))));
        services.AddSingleton<IPlaceFinder>(_ => new GeoDatabase(options.GeoDatabasePath));
        services.AddSingleton(provider => new EventFactory(
            options,
            provider.GetRequiredService<SessionKeyFactory>(),
            provider.GetRequiredService<IPlaceFinder>(),
            new NetworkList(options.BlockedNetworks),
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton(provider => new RecorderPasses(secret, provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton(new RecordingOptions());
        services.AddSingleton<RecordingReader>();
        services.AddSingleton<ErrorAllowance>();
        services.AddSingleton<EventIntake>();
        services.AddSingleton<CollectorHealth>();
        services.AddSingleton<CollectorTotals>();
        services.AddSingleton<CollectorMetrics>();
        services.AddSingleton<EventSpool>();
        services.AddSingleton<BatchWriter>();
        services.AddSingleton<SiteDirectory>();
        services.AddHostedService(static provider => provider.GetRequiredService<SiteDirectory>());
        services.AddHostedService<EventWriterService>();
        services.AddHostedService<SpoolReplayService>();
        services.AddHostedService<CollectorReporter>();
        return services;
    }
}
