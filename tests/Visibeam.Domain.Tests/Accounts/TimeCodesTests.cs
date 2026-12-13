using Visibeam.Domain.Accounts;

namespace Visibeam.Domain.Tests.Accounts;

public sealed class TimeCodesTests
{
    private static readonly byte[] _key = "12345678901234567890"u8.ToArray();

    [Theory]
    [InlineData(59, "287082")]
    [InlineData(1111111109, "081804")]
    [InlineData(1111111111, "050471")]
    [InlineData(1234567890, "005924")]
    [InlineData(2000000000, "279037")]
    [InlineData(20000000000, "353130")]
    public void Compute_MatchesTheVectorsOfTheStandard(long seconds, string expected) =>
        Assert.Equal(expected, TimeCodes.Compute(_key, TimeCodes.StepAt(DateTimeOffset.FromUnixTimeSeconds(seconds))));

    [Fact]
    public void FindStep_AllowsOneStepAroundAndNothingUsed()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1111111109);
        var step = TimeCodes.StepAt(now);

        Assert.Equal(step, TimeCodes.FindStep(_key, TimeCodes.Compute(_key, step), now, 0));
        Assert.Equal(step - 1, TimeCodes.FindStep(_key, TimeCodes.Compute(_key, step - 1), now, 0));
        Assert.Equal(step + 1, TimeCodes.FindStep(_key, TimeCodes.Compute(_key, step + 1), now, 0));
        Assert.Null(TimeCodes.FindStep(_key, TimeCodes.Compute(_key, step - 2), now, 0));
        Assert.Null(TimeCodes.FindStep(_key, TimeCodes.Compute(_key, step + 2), now, 0));
        Assert.Null(TimeCodes.FindStep(_key, TimeCodes.Compute(_key, step), now, step));
        Assert.Null(TimeCodes.FindStep(_key, TimeCodes.Compute(_key, step - 1), now, step));
        Assert.Null(TimeCodes.FindStep(_key, "", now, 0));
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("f", "MY")]
    [InlineData("foobar", "MZXW6YTBOI")]
    [InlineData("12345678901234567890", "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ")]
    public void Base32_MatchesTheStandard(string text, string expected) => Assert.Equal(expected, Base32.Encode(System.Text.Encoding.ASCII.GetBytes(text)));

    [Fact]
    public void Address_KeepsStrangeNamesOutOfTheQuery() => Assert.Equal(
        "otpauth://totp/Beam%20%26%20Co:nino%3Fsecret%3DX%40example.test?secret=ABC&issuer=Beam%20%26%20Co",
        AuthenticatorAddress.Create("Beam & Co", "nino?secret=X@example.test", "ABC"));
}
