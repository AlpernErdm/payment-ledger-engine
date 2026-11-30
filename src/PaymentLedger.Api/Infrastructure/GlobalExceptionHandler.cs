using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PaymentLedger.Application.Common;

namespace PaymentLedger.Api.Infrastructure;

internal sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const int ClientClosedRequest = 499;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var failure = Classify(exception, httpContext);

        if (failure.Status >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            LogHandled(logger, failure.Code, exception.GetType().Name, httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = failure.Status;

        var problem = new ProblemDetails
        {
            Status = failure.Status,
            Title = failure.Title,
            Detail = failure.Detail,
            Extensions = { [ProblemDetailsConventions.CodeKey] = failure.Code },
        };

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem,
        });
    }

    private static HandledFailure Classify(Exception exception, HttpContext httpContext) => exception switch
    {
        ConcurrencyConflictException conflict => new(
            StatusCodes.Status409Conflict,
            "CONCURRENCY_CONFLICT",
            "Concurrency conflict",
            conflict.Message),
        UniqueConstraintViolationException => new(
            StatusCodes.Status409Conflict,
            "DUPLICATE_RESOURCE",
            "Duplicate resource",
            "A resource with the same unique value already exists."),
        BadHttpRequestException badRequest => new(
            badRequest.StatusCode,
            "BAD_REQUEST",
            "Bad request",
            badRequest.Message),
        OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested => new(
            ClientClosedRequest,
            "REQUEST_CANCELLED",
            "Request cancelled",
            "The client closed the request before it completed."),
        _ => new(
            StatusCodes.Status500InternalServerError,
            "INTERNAL_ERROR",
            "Internal server error",
            "An unexpected error occurred. Use the traceId when contacting support."),
    };

    [LoggerMessage(EventId = 5000, Level = LogLevel.Error, Message = "Unhandled exception for {Method} {Path}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, string path);

    [LoggerMessage(EventId = 4090, Level = LogLevel.Warning, Message = "{Code} ({ExceptionType}) for {Method} {Path}")]
    private static partial void LogHandled(ILogger logger, string code, string exceptionType, string method, string path);

    private sealed record HandledFailure(int Status, string Code, string Title, string Detail);
}
