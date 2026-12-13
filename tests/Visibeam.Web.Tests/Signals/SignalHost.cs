using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Branding;
using Visibeam.Storage;
using Visibeam.Testing;
using Visibeam.Web.Billing;
using Visibeam.Web.Brands;
using Visibeam.Web.Features.Signals;
using Visibeam.Web.Mail;

namespace Visibeam.Web.Tests.Signals;

internal sealed class SignalHost : IAsyncDisposable
{
    private readonly ServiceProvider _services;

    public SignalHost(TestDatabase database, FakeTimeProvider clock, KeptMail mail)
    {
        var settings = new ConfigurationBuilder().AddInMemoryCollection([new("Mail:PublicUrl", "https://stats.example/")]).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        services.AddSingleton<IConfiguration>(settings);
        services.AddSingleton<TimeProvider>(clock);
        services.AddSingleton(new BrandingOptions());
        services.AddWebStorage(database.Options);
        services.AddSignals(settings);
        services.AddPlans(settings);
        services.AddBrands();
        services.AddSingleton<IMailSender>(mail);
        _services = services.BuildServiceProvider(validateScopes: true);
    }

    public T Get<T>()
        where T : notnull => _services.GetRequiredService<T>();

    public Task RunAsync() => Get<SignalRun>().RunAsync(CancellationToken.None);

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
