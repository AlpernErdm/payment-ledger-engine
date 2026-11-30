using System.Diagnostics;

namespace PaymentLedger.Api.Infrastructure;

internal static class ProblemDetailsConventions
{
    public const string CodeKey = "code";
    public const string TraceIdKey = "traceId";
    public const string CorrelationIdKey = "correlationId";

    public static void Customize(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        var httpContext = context.HttpContext;

        problem.Instance ??= $"{httpContext.Request.Method} {httpContext.Request.Path}";
        problem.Extensions[TraceIdKey] = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        problem.Extensions.TryAdd(CorrelationIdKey, CorrelationIdMiddleware.Get(httpContext));
        problem.Extensions.TryAdd(CodeKey, DefaultCode(problem.Status ?? httpContext.Response.StatusCode));
    }

    private static string DefaultCode(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "VALIDATION_FAILED",
        StatusCodes.Status401Unauthorized => "UNAUTHORIZED",
        StatusCodes.Status403Forbidden => "FORBIDDEN",
        StatusCodes.Status404NotFound => "NOT_FOUND",
        StatusCodes.Status405MethodNotAllowed => "METHOD_NOT_ALLOWED",
        StatusCodes.Status409Conflict => "CONFLICT",
        StatusCodes.Status413PayloadTooLarge => "PAYLOAD_TOO_LARGE",
        StatusCodes.Status415UnsupportedMediaType => "UNSUPPORTED_MEDIA_TYPE",
        StatusCodes.Status429TooManyRequests => "RATE_LIMITED",
        _ => "INTERNAL_ERROR",
    };
}
