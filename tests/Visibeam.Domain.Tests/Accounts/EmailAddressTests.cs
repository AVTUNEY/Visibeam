using Visibeam.Domain.Accounts;

namespace Visibeam.Domain.Tests.Accounts;

public sealed class EmailAddressTests
{
    [Theory]
    [InlineData(" Nino@Example.Test ", "nino@example.test")]
    [InlineData("nino", null)]
    [InlineData("@example.test", null)]
    [InlineData("nino@", null)]
    [InlineData("a@b@c", null)]
    [InlineData("a b@example.test", null)]
    [InlineData("a@example.test\r\nBcc: x@evil.example", null)]
    [InlineData(null, null)]
    public void Normalize_AcceptsOnePlainAddress(string? value, string? expected) => Assert.Equal(expected, EmailAddress.Normalize(value));
}
