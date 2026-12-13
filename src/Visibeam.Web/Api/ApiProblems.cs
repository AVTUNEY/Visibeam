namespace Visibeam.Web.Api;

internal static class ApiProblems
{
    private static readonly Dictionary<string, int> _statuses = new(StringComparer.Ordinal)
    {
        ["NotAllowed"] = StatusCodes.Status403Forbidden,
        ["NotFound"] = StatusCodes.Status404NotFound,
        ["Changed"] = StatusCodes.Status409Conflict,
        ["SlugTaken"] = StatusCodes.Status409Conflict,
        ["PlanLimitReached"] = StatusCodes.Status409Conflict,
        ["PaymentOverdue"] = StatusCodes.Status409Conflict,
        ["TooMany"] = StatusCodes.Status409Conflict,
        ["NobodyToSendTo"] = StatusCodes.Status409Conflict,
        ["MailIsOff"] = StatusCodes.Status409Conflict,
    };

    public static ApiProblem NotFound { get; } = Of(StatusCodes.Status404NotFound, "NotFound");

    public static ApiProblem ReadOnlyKey { get; } = Of(StatusCodes.Status403Forbidden, "ReadOnlyKey");

    public static ApiProblem AccessChanged { get; } = Of(StatusCodes.Status403Forbidden, "AccessChanged");

    public static ApiProblem WorkspaceClosed { get; } = Of(StatusCodes.Status403Forbidden, "WorkspaceClosed");

    public static ApiProblem Unavailable { get; } = Of(StatusCodes.Status503ServiceUnavailable, "Unavailable");

    public static ApiProblem TooManyRequests { get; } = Of(StatusCodes.Status429TooManyRequests, "TooManyRequests");

    public static ApiProblem NoKey { get; } = Of(StatusCodes.Status401Unauthorized, "InvalidKey");

    public static ApiProblem Unexpected { get; } = Of(StatusCodes.Status500InternalServerError, "Unexpected");

    public static ApiProblem Invalid(string detail) => new(Title(StatusCodes.Status400BadRequest), StatusCodes.Status400BadRequest, detail, "invalidRequest");

    public static ApiProblem Status(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => NoKey,
        StatusCodes.Status404NotFound => Of(status, "NoSuchAddress"),
        StatusCodes.Status405MethodNotAllowed => Of(status, "NoSuchMethod"),
        StatusCodes.Status413PayloadTooLarge => Of(status, "TooLarge"),
        StatusCodes.Status415UnsupportedMediaType => Of(status, "NotJson"),
        StatusCodes.Status429TooManyRequests => TooManyRequests,
        >= StatusCodes.Status500InternalServerError => Unexpected,
        _ => Invalid(ApiTexts.Of("problem.Unreadable")),
    };

    public static ApiProblem? Of<TProblem>(TProblem problem)
        where TProblem : struct, Enum
    {
        var name = problem.ToString();
        return name is "None" or "Done" or "Sent" ? null : Of(_statuses.GetValueOrDefault(name, StatusCodes.Status400BadRequest), name);
    }

    private static ApiProblem Of(int status, string name) =>
        new(Title(status), status, ApiTexts.Of($"problem.{name}"), $"{char.ToLowerInvariant(name[0])}{name[1..]}");

    private static string Title(int status) => ApiTexts.Of($"status.{status}");
}
