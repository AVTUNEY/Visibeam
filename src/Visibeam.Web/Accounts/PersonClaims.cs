using System.Security.Claims;
using Visibeam.Storage.Accounts;

namespace Visibeam.Web.Accounts;

public static class PersonClaims
{
    private const string TimeZone = "zone";

    public static ClaimsPrincipal Create(PersonIdentity person, string scheme)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, person.Id.ToString()),
            new(ClaimTypes.Name, person.DisplayName),
            new(ClaimTypes.Email, person.Email),
        ];
        if (person.TimeZone is { } zone)
        {
            claims.Add(new(TimeZone, zone));
        }

        return new(new ClaimsIdentity(claims, scheme));
    }

    public static Guid? PersonId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static string? TimeZoneId(this ClaimsPrincipal principal) => principal.FindFirstValue(TimeZone);
}
