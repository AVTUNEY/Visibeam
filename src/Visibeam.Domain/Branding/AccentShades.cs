namespace Visibeam.Domain.Branding;

public sealed record AccentShades(string Light, string LightWash, string Dark, string DarkWash)
{
    private const double LeastContrast = 4.5;
    private const double LightWashShare = 0.1;
    private const double DarkWashShare = 0.22;
    private const int Steps = 100;

    private static readonly RgbColor[] _lightGrounds = [new(255, 255, 255), new(245, 245, 247), new(235, 235, 240)];
    private static readonly RgbColor[] _darkGrounds = [new(0, 0, 0), new(28, 28, 30), new(44, 44, 46)];

    public static AccentShades From(RgbColor accent)
    {
        var (light, lightWash) = Adjust(accent, RgbColor.Black, _lightGrounds, LightWashShare);
        var (dark, darkWash) = Adjust(accent, RgbColor.White, _darkGrounds, DarkWashShare);
        return new(light.ToString(), lightWash.ToString(), dark.ToString(), darkWash.ToString());
    }

    private static (RgbColor Shade, RgbColor Wash) Adjust(RgbColor accent, RgbColor towards, RgbColor[] grounds, double washShare)
    {
        var card = towards == RgbColor.Black ? grounds[0] : grounds[1];
        for (var step = 0; step < Steps; step++)
        {
            var shade = accent.Mix(towards, (double)step / Steps);
            var wash = card.Mix(shade, washShare);
            if (grounds.Append(wash).All(ground => shade.ContrastWith(ground) >= LeastContrast))
            {
                return (shade, wash);
            }
        }

        return (towards, card.Mix(towards, washShare));
    }
}
