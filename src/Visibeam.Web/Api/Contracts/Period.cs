namespace Visibeam.Web.Api.Contracts;

internal sealed record Period(DateTimeOffset From, DateTimeOffset Until, string Zone);
