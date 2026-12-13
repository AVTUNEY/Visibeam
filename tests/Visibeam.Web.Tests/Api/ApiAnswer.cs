using System.Net;

namespace Visibeam.Web.Tests.Api;

internal sealed record ApiAnswer(string Operation, HttpStatusCode Status, string Body, string? ContentType)
{
    public bool IsProblem => ContentType == "application/problem+json";
}
