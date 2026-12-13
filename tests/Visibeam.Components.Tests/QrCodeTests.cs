using System.Security.Cryptography;
using System.Text;
using Bunit;
using Visibeam.Components.Codes;

namespace Visibeam.Components.Tests;

public sealed class QrCodeTests : BunitContext
{
    [Theory]
    [InlineData(5, 21)]
    [InlineData(14, 21)]
    [InlineData(15, 25)]
    [InlineData(122, 45)]
    [InlineData(123, 49)]
    [InlineData(213, 57)]
    [InlineData(214, 61)]
    [InlineData(666, 97)]
    public void Size_GrowsWithTheText(int length, int expected) => Assert.Equal(expected, QrCode.Create(new string('a', length)).GetLength(0));

    [Theory]
    [InlineData("HELLO", 0, "32FBC389880456D5")]
    [InlineData("https://go.example/q/spring", 0, "74214A79FB185A21")]
    [InlineData("otpauth://totp/Visibeam:owner%40example.test?secret=GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ&issuer=Visibeam", 0, "FA4A406A2DD62DAD")]
    [InlineData("b", 665, "0A33E3125D329BFE")]
    public void Picture_IsTheOneThatAnIndependentReaderUnderstood(string text, int more, string expected) =>
        Assert.Equal(expected, Fingerprint(QrCode.Create(text + new string('b', more))));

    [Fact]
    public void LongerText_IsRefused()
    {
        Assert.Equal(666, QrCode.LongestText);
        Assert.Throws<ArgumentOutOfRangeException>(() => QrCode.Create(new string('a', QrCode.LongestText + 1)));
    }

    [Fact]
    public void Component_DrawsOneSquarePerDarkModuleWithALabel()
    {
        var dark = QrCode.Create("otpauth://totp/A:b?secret=C").Cast<bool>().Count(static isDark => isDark);

        var code = Render<VbQrCode>(parameters => parameters.Add(item => item.Value, "otpauth://totp/A:b?secret=C").Add(item => item.Label, "Key"));

        Assert.Equal(dark, code.Find("path").GetAttribute("d")!.Count(static letter => letter == 'M'));
        Assert.Equal("Key", code.Find("svg[role=img]").GetAttribute("aria-label"));
        Assert.Equal("-4 -4 37 37", code.Find("svg").GetAttribute("viewBox"));
    }

    private static string Fingerprint(bool[,] grid) =>
        Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(string.Concat(grid.Cast<bool>().Select(static isDark => isDark ? '1' : '0')))))[..16];
}
