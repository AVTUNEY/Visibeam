using System.Security.Claims;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Accounts;

namespace Visibeam.Web.Accounts;

public static class PersonClaims
{
    private const string TimeZone = "zone";
    private const string Session = "session";
    private const string ThemeName = "theme";
    private const string Language = "language";
    private const string FirstDay = "first-day";
    private const string Range = "range";

    public static ClaimsPrincipal Create(PersonIdentity person, string scheme)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, person.Id.ToString()),
            new(ClaimTypes.Name, person.DisplayName),
            new(ClaimTypes.Email, person.Email),
            new(Session, person.SessionId.ToString()),
            new(ClaimTypes.Role, person.Role.ToString()),
            new(ThemeName, person.Theme),
        ];
        AddIfChosen(claims, TimeZone, person.TimeZone);
        AddIfChosen(claims, Language, person.Culture);
        AddIfChosen(claims, FirstDay, person.FirstDayOfWeek?.ToString());
        AddIfChosen(claims, Range, person.StandardRange);
        return new(new ClaimsIdentity(claims, scheme));
    }

    public static Guid? PersonId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static Guid? SessionId(this ClaimsPrincipal principal) => Guid.TryParse(principal.FindFirstValue(Session), out var id) ? id : null;

    public static string? TimeZoneId(this ClaimsPrincipal principal) => principal.FindFirstValue(TimeZone);

    public static string? Theme(this ClaimsPrincipal principal) => principal.FindFirstValue(ThemeName);

    public static string? Culture(this ClaimsPrincipal principal) => principal.FindFirstValue(Language);

    public static DayOfWeek? FirstDayOfWeek(this ClaimsPrincipal principal) =>
        Enum.TryParse<DayOfWeek>(principal.FindFirstValue(FirstDay), out var day) ? day : null;

    public static RangeSelection? StandardRange(this ClaimsPrincipal principal) => RangeSelection.Parse(principal.FindFirstValue(Range));

    public static bool IsAdministrator(this ClaimsPrincipal principal) => principal.IsInRole(nameof(InstallationRole.Administrator));

    private static void AddIfChosen(List<Claim> claims, string type, string? value)
    {
        if (value is not null)
        {
            claims.Add(new(type, value));
        }
    }
}
