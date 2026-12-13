using Visibeam.Domain.Branding;

namespace Visibeam.Domain.Tests.Branding;

public sealed class AccentShadesTests
{
    private static readonly string[] _lightGrounds = ["#ffffff", "#f5f5f7", "#ebebf0"];
    private static readonly string[] _darkGrounds = ["#000000", "#1c1c1e", "#2c2c2e"];

    [Fact]
    public void EveryColour_ReachesTheContrastOnEveryGround()
    {
        for (var red = 0; red <= 255; red += 51)
        {
            for (var green = 0; green <= 255; green += 51)
            {
                for (var blue = 0; blue <= 255; blue += 51)
                {
                    var shades = AccentShades.From(new((byte)red, (byte)green, (byte)blue));

                    Assert.All([.. _lightGrounds, shades.LightWash], ground => Assert.True(Contrast(shades.Light, ground) >= 4.5, $"{shades} on {ground}"));
                    Assert.All([.. _darkGrounds, shades.DarkWash], ground => Assert.True(Contrast(shades.Dark, ground) >= 4.5, $"{shades} on {ground}"));
                }
            }
        }
    }

    [Fact]
    public void AReadableColour_StaysAsChosen()
    {
        Assert.Equal("#0b4f9e", AccentShades.From(RgbColor.Parse("#0B4F9E")!.Value).Light);
        Assert.Equal("#7fc4ff", AccentShades.From(RgbColor.Parse("#7fc4ff")!.Value).Dark);
        Assert.NotEqual("#ffe600", AccentShades.From(RgbColor.Parse("#ffe600")!.Value).Light);
    }

    [Fact]
    public void Contrast_MatchesKnownPairs()
    {
        Assert.Equal(21, Contrast("#000000", "#ffffff"), 3);
        Assert.Equal(4.54, Contrast("#767676", "#ffffff"), 2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("#12345g")]
    [InlineData("#1234567")]
    [InlineData("#00000;background:url(//evil)")]
    public void OnlySixDigits_AreAColour(string? text) => Assert.Null(RgbColor.Parse(text));

    private static double Contrast(string first, string second) => RgbColor.Parse(first)!.Value.ContrastWith(RgbColor.Parse(second)!.Value);
}
