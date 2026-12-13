using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Domain.Accounts;
using Visibeam.Storage.Protection;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Accounts;

internal static partial class AccountCase
{
    public const string Password = "a password for tests";

    private static readonly Uri _signIn = new("http://localhost/sign-in?to=%2Fsettings");

    public static async Task<string> GivePasswordAsync(TestDatabase database, Guid person)
    {
        var hash = new PasswordHasher<object>().HashPassword(person, Password);
        await database.ExecuteAsync($"update people set password_hash = '{hash}', email = '{person:N}@example.test' where id = '{person}'");
        await database.ExecuteAsync("update installation set completed_at = coalesce(completed_at, now())");
        return $"{person:N}@example.test";
    }

    public static async Task SignInAsync(Browser browser, string email, string password = Password)
    {
        await browser.OpenAsync(_signIn.PathAndQuery);
        await browser.SubmitAsync("sign-in", ("Form.Email", email), ("Form.Password", password));
    }

    public static async Task<string> CodeAsync(WebHost host, TestDatabase database, Guid person, int ahead = 0)
    {
        var stored = await database.ScalarAsync<string>($"select protected_key from second_factors where person_id = '{person}'");
        var key = host.Services.GetRequiredService<ISecretProtector>().Unprotect(person, stored)!;
        return TimeCodes.Compute(key, TimeCodes.StepAt(TimeProvider.System.GetUtcNow()) + ahead);
    }

    public static string FirstBackupCode(string page) => BackupCode().Match(page).Value;

    public static Task RewindAsync(TestDatabase database, Guid person) =>
        database.ExecuteAsync($"update second_factors set last_step = 0 where person_id = '{person}'");

    [GeneratedRegex("[A-Z2-9]{4}(-[A-Z2-9]{4}){3}")]
    private static partial Regex BackupCode();
}
