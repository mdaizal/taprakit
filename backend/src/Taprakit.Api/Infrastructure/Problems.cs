using System.Text.RegularExpressions;

namespace Taprakit.Api.Infrastructure;

internal static class ErrorCodes
{
    public const string ValidationFailed = "validation-failed";
    public const string Unauthenticated = "unauthenticated";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not-found";
    public const string Conflict = "conflict";
    public const string RuleBroken = "rule-broken";
    public const string TooManyRequests = "too-many-requests";
    public const string ServerError = "server-error";

    public static string ForStatus(int status) => status switch
    {
        400 => ValidationFailed,
        401 => Unauthenticated,
        403 => Forbidden,
        404 => NotFound,
        409 => Conflict,
        422 => RuleBroken,
        429 => TooManyRequests,
        >= 500 => ServerError,
        _ => "bad-request",
    };
}

/// <summary>Every error response is ProblemDetails with a stable <c>code</c> extension clients can switch on.</summary>
internal static partial class Problems
{
    public static ProblemHttpResult NotFound(string? detail = null) =>
        Create(StatusCodes.Status404NotFound, ErrorCodes.NotFound, detail);

    public static ProblemHttpResult Forbidden(string? detail = null) =>
        Create(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, detail ?? "You are not allowed to do this.");

    /// <summary>422: a well-formed request that breaks a business rule.</summary>
    public static ProblemHttpResult RuleBroken(string code, string detail) =>
        Create(StatusCodes.Status422UnprocessableEntity, Checked(code), detail);

    private static ProblemHttpResult Create(int status, string code, string? detail) =>
        TypedResults.Problem(statusCode: status, detail: detail,
            extensions: new Dictionary<string, object?> { ["code"] = code });

    // Fails fast when someone invents a code that does not follow the area.reason shape.
    private static string Checked(string code) =>
        AreaKey().IsMatch(code)
            ? code
            : throw new ArgumentException($"Error code '{code}' must look like stats.range-too-large.", nameof(code));

    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+)*\.[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex AreaKey();
}
