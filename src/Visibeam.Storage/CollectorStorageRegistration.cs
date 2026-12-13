using Microsoft.Extensions.DependencyInjection;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Reporting;
using Visibeam.Ingestion.Sites;
using Visibeam.Storage.Events;
using Visibeam.Storage.Sites;

namespace Visibeam.Storage;

public static class CollectorStorageRegistration
{
    public static IServiceCollection AddCollectorStorage(this IServiceCollection services, DatabaseOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<CollectorDataSource>();
        services.AddSingleton<IEventStore, PostgresEventStore>();
        services.AddSingleton<ISiteSource, PostgresSiteSource>();
        services.AddSingleton<ICollectorReportStore, CollectorReportStore>();
        services.AddHostedService<ReceiptCleanup>();
        services.AddHostedService<PartitionPreparation>();
        return services;
    }
}
