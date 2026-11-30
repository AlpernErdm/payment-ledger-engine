using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PaymentLedger.Api.Infrastructure;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Domain.Common;

namespace PaymentLedger.Api.Controllers;

[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected const string ProblemJson = "application/problem+json";

    protected IActionResult OkOrProblem<T>(Result<T> result) =>
        result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);

    protected IActionResult ToProblem(Error error) =>
        error is ValidationError validation ? ToValidationProblem(validation) : CreateProblem(error);

    protected ObjectResult CreateProblem(
        int statusCode,
        string code,
        string title,
        string? detail,
        IReadOnlyDictionary<string, object?>? extensions = null)
    {
        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode, title, detail: detail);
        problem.Extensions[ProblemDetailsConventions.CodeKey] = code;

        foreach (var (key, value) in extensions ?? new Dictionary<string, object?>())
        {
            problem.Extensions[key] = value;
        }

        return new ObjectResult(problem) { StatusCode = statusCode, ContentTypes = { ProblemJson } };
    }

    private ObjectResult CreateProblem(Error error)
    {
        var (statusCode, title) = error.Type switch
        {
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Authentication failed"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource not found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorType.PreconditionFailed => (StatusCodes.Status412PreconditionFailed, "Precondition failed"),
            ErrorType.BusinessRule => (StatusCodes.Status422UnprocessableEntity, "Business rule violation"),
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation failed"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error"),
        };

        return CreateProblem(statusCode, error.Code, title, error.Message);
    }

    private ObjectResult ToValidationProblem(ValidationError validation)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in validation.Failures)
        {
            foreach (var message in messages)
            {
                modelState.AddModelError(field, message);
            }
        }

        var problem = ProblemDetailsFactory.CreateValidationProblemDetails(
            HttpContext,
            modelState,
            StatusCodes.Status400BadRequest,
            title: "Validation failed",
            detail: validation.Message);
        problem.Extensions[ProblemDetailsConventions.CodeKey] = validation.Code;

        return new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest, ContentTypes = { ProblemJson } };
    }
}
