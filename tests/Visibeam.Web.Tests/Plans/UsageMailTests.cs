using Microsoft.Extensions.Time.Testing;
using Visibeam.Testing;
using Visibeam.Web.Tests.Signals;

namespace Visibeam.Web.Tests.Plans;

[Trait("Category", "Docker")]
public sealed class UsageMailTests(TestDatabase database)
{
    [Fact]
    public async Task Owners_GetOneLetterPerLevelInTheirLanguage()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 5, 3, 12, 0, 0, TimeSpan.Zero));
        var mail = new KeptMail();
        await using var host = new SignalHost(database, clock, mail);
        var tenant = await database.CreateTenantAsync("Acme");
        var address = $"{tenant.PersonId:N}@example.test";
        await database.ExecuteAsync($"update people set email = '{address}', culture = 'ka' where id = '{tenant.PersonId}'");
        await database.GiveAsync(tenant, new() { MonthlyEvents = 1_000, GraceEvents = 70 });
        await database.UseEventsAsync(tenant, new(2026, 5, 2), 850);

        await host.RunAsync();
        await host.RunAsync();

        var letter = Assert.Single(mail.To(address));
        Assert.Contains("ამ თვის ღონისძიებების", letter.Subject, StringComparison.Ordinal);
        Assert.Contains("85%", letter.Text, StringComparison.Ordinal);
        Assert.Contains($"https://stats.example/w/{tenant.Access.Slug}/plan", letter.Text, StringComparison.Ordinal);
        Assert.Equal("", letter.UnsubscribeUrl);

        await database.UseEventsAsync(tenant, new(2026, 5, 3), 150);
        await host.RunAsync();
        Assert.Equal(2, mail.To(address).Count());
    }
}
