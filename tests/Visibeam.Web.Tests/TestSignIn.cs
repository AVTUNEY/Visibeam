using Microsoft.AspNetCore.Identity;
using Visibeam.Storage.Accounts;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

internal static class TestSignIn
{
    private const string Password = "a password for tests";

    public static async Task<string> OpenAsync(TestDatabase database, TestTenant tenant)
    {
        var hash = new PasswordHasher<object>().HashPassword(tenant, Password);
        await database.ExecuteAsync($"update people set password_hash = '{hash}' where id = '{tenant.PersonId}'");
        var email = await database.ScalarAsync<string>($"select email from people where id = '{tenant.PersonId}'");
        return (await new SignInService(database.Web, TimeProvider.System).SignInAsync(email, Password, TestContext.Current.CancellationToken))!;
    }
}
