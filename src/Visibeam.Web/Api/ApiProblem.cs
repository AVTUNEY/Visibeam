namespace Visibeam.Web.Api;

internal sealed record ApiProblem(string Title, int Status, string Detail, string Code) : IResult
{
    public const string ContentType = "application/problem+json";

    public Task ExecuteAsync(HttpContext httpContext) =>
        Results.Json(this, statusCode: Status, contentType: ContentType).ExecuteAsync(httpContext);
}
