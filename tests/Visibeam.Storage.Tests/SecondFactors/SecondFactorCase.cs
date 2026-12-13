using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Accounts;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.SecondFactors;
using Visibeam.Storage.Tests.Protection;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.SecondFactors;

internal sealed class SecondFactorCase(TestDatabase database)
{
    public const string Password = "the password of this person";

    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 1, 9, 0, 5, TimeSpan.Zero));

    public SignInService SignIn => new(database.Web, Clock);

    public SecondStepService Steps => new(database.Web, new PlainProtector(), Clock);

    public SecondFactorService Service => new(database.Web, new PlainProtector(), Clock);

    public static string CodeOf(SecondFactorKey key, long step) => TimeCodes.Compute(Decode(key.Key), step);

    public async Task<Guid> PersonAsync(InstallationRole role = InstallationRole.Standard)
    {
        var person = await database.AddPersonAsync($"Nino {Guid.NewGuid():N}", role);
        var hash = new PasswordHasher<object>().HashPassword(person, Password);
        await database.ExecuteAsync($"update people set password_hash = '{hash}' where id = '{person}'");
        return person;
    }

    public Task<SignInOutcome> PasswordAsync(Guid person, string password = Password) => SignIn.BeginAsync($"{person:N}@example.test", password, "Firefox", Token);

    public async Task<PersonIdentity> SessionAsync(Guid person) =>
        (await SignIn.FindPersonAsync((await PasswordAsync(person)).Token!, Token))!;

    public async Task<(SecondFactorKey Key, IReadOnlyList<string> Codes)> TurnOnAsync(Guid person)
    {
        var key = (await Service.BeginAsync(person, Token))!;
        var change = await Service.ConfirmAsync(person, Guid.NewGuid(), NextCode(key), Token);
        Assert.Equal(SecondFactorProblem.None, change.Problem);
        return (key, change.Codes);
    }

    public string NextCode(SecondFactorKey key)
    {
        Clock.Advance(TimeSpan.FromSeconds(30));
        return CodeOf(key, TimeCodes.StepAt(Clock.GetUtcNow()));
    }

    private static byte[] Decode(string key)
    {
        var bits = string.Concat(key.Select(static letter => Convert.ToString(Alphabet.IndexOf(letter, StringComparison.Ordinal), 2).PadLeft(5, '0')));
        return [.. bits.Chunk(8).Select(static chunk => Convert.ToByte(new string(chunk), 2))];
    }
}
