using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Sessions;
using Visibeam.Components.Marks;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Sessions;

public sealed class SessionNames(IStringLocalizer<Text> text)
{
    private const int ShortCode = 8;

    private readonly ValueNames _names = new(text);

    public string Visitor(Guid id, string? identity) => identity ?? text["SessionAnonymous", Code(id)];

    public static string Code(Guid id) => id.ToString("N", CultureInfo.InvariantCulture)[..ShortCode];

    public string? Place(SessionVisitor visitor)
    {
        string?[] parts = [visitor.City ?? visitor.Region, visitor.Country is { } country ? ValueNames.Country(country) : null];
        return string.Join(", ", parts.OfType<string>()) is { Length: > 0 } place ? place : null;
    }

    public static Mark? Flag(SessionVisitor visitor) => Mark.Flag(visitor.Country);

    public string? Device(SessionVisitor visitor) => visitor.Device is { } device ? _names.Of(FilterField.Device, device) : null;

    public string? Software(SessionVisitor visitor) =>
        string.Join(", ", new[] { visitor.Browser, visitor.OperatingSystem }.OfType<string>()) is { Length: > 0 } software ? software : null;

    public string? Language(string? code) => code is { Length: > 0 } ? _names.Of(FilterField.Language, code.Split('-')[0].ToLowerInvariant()) : null;
}
