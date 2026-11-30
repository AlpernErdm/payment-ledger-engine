using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PaymentLedger.Api.Infrastructure;
using PaymentLedger.Api.Security;

namespace PaymentLedger.Api.Controllers;

[Route("api/v1/auth")]
[Tags("Authentication")]
[AllowAnonymous]
public sealed class AuthController(IAccessTokenIssuer tokenIssuer) : ApiControllerBase
{
    [HttpPost("token")]
    [EnableRateLimiting(RateLimitPolicies.Token)]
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
}
