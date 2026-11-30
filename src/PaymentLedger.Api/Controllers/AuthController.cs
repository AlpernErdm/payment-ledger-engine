using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PaymentLedger.Api.Infrastructure;
using PaymentLedger.Api.Security;
using PaymentLedger.Application.CustomerAccess;

namespace PaymentLedger.Api.Controllers;

[Route("api/v1/auth")]
[Tags("Authentication")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicies.Token)]
public sealed class AuthController(
    IAccessTokenIssuer tokenIssuer,
    ICustomerAccessService customerAccess,
    ICustomerRegistrationService customerRegistration) : ApiControllerBase
{
    [HttpPost("customers/register")]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> RegisterCustomer(RegisterCustomerRequest request, CancellationToken cancellationToken)
    {
        var result = await customerRegistration.RegisterAsync(request, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, tokenIssuer.IssueForCustomer(result.Value))
            : ToProblem(result.Error);
    }

    [HttpPost("token")]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    public IActionResult IssueToken(TokenRequest request)
    {
        var token = tokenIssuer.Issue(request.ClientId, request.ClientSecret);
        return token is null
            ? CreateProblem(
                StatusCodes.Status401Unauthorized,
                "INVALID_CLIENT",
                "Invalid client credentials",
                "The client id or client secret is incorrect.")
            : Ok(token);
    }

    [HttpPost("customers/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> ActivateDigitalBanking(
        ActivateDigitalBankingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await customerAccess.ActivateAsync(request, cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblem(result.Error);
    }

    [HttpPost("customers/token")]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> IssueCustomerToken(CustomerSignInRequest request, CancellationToken cancellationToken)
    {
        var result = await customerAccess.SignInAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(tokenIssuer.IssueForCustomer(result.Value)) : ToProblem(result.Error);
    }
}
