using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Microsoft.Net.Http.Headers;
using Visibeam.Storage;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Api;

internal sealed partial class ApiFaults(RequestDelegate next, ILogger<ApiFaults> logger)
{
    private const string InvalidDataClass = "22";
    private static readonly CultureInfo _culture = CreateCulture();

    public async Task InvokeAsync(HttpContext context)
    {
        CultureInfo.CurrentCulture = _culture;
        CultureInfo.CurrentUICulture = _culture;
        try
        {
            await next(context);
        }
        catch (Exception exception) when (!context.Response.HasStarted && ProblemOf(context, exception) is { } problem)
        {
            context.Response.Clear();
            context.Response.Headers[HeaderNames.CacheControl] = "no-store";
            await problem.ExecuteAsync(context);
            return;
        }

        if (!context.Response.HasStarted && context.Response.StatusCode >= StatusCodes.Status400BadRequest && context.Response.ContentType is null)
        {
            await ApiProblems.Status(context.Response.StatusCode).ExecuteAsync(context);
        }
    }

    private ApiProblem? ProblemOf(HttpContext context, Exception exception)
    {
        if (context.RequestAborted.IsCancellationRequested)
        {
            return null;
        }

        switch (exception)
        {
            case BadHttpRequestException { StatusCode: StatusCodes.Status400BadRequest } unreadable:
                return ApiProblems.Invalid(Explain(unreadable));
            case BadHttpRequestException other:
                return ApiProblems.Status(other.StatusCode);
            case AccessChangedException:
                return ApiProblems.AccessChanged;
            case var fault when StorageFaults.IsFault(fault):
                return IsInvalidData(fault) ? ApiProblems.Invalid(ApiTexts.Of("problem.Unstorable")) : Unavailable(fault);
            default:
                RequestFailed(exception);
                return ApiProblems.Unexpected;
        }
    }

    private ApiProblem Unavailable(Exception exception)
    {
        StorageFailed(exception);
        return ApiProblems.Unavailable;
    }

    private static string Explain(BadHttpRequestException exception) => exception.InnerException is JsonException { Path: { Length: > 0 } path }
        ? ApiTexts.With("problem.BodyPart", path)
        : ApiTexts.Of("problem.Unreadable");

    private static bool IsInvalidData(Exception exception) =>
        exception is DbException { SqlState: { } state }
            ? state.StartsWith(InvalidDataClass, StringComparison.Ordinal)
            : exception.InnerException is { } inner && IsInvalidData(inner);

    private static CultureInfo CreateCulture()
    {
        var culture = (CultureInfo)Languages.All[0].Clone();
        culture.DateTimeFormat.FirstDayOfWeek = DayOfWeek.Monday;
        return CultureInfo.ReadOnly(culture);
    }

    [LoggerMessage(3201, LogLevel.Error, "A request to the API could not reach the database.")]
    private partial void StorageFailed(Exception exception);

    [LoggerMessage(3202, LogLevel.Error, "A request to the API failed.")]
    private partial void RequestFailed(Exception exception);
}
