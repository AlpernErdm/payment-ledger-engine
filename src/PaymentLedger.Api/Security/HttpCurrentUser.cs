using PaymentLedger.Application.Abstractions.Security;

namespace PaymentLedger.Api.Security;

internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? CustomerId
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user is null || !user.IsInRole(Roles.Customer))
            {
                return null;
            }

            return Guid.TryParse(user.FindFirst(AccessTokenIssuer.CustomerIdClaim)?.Value, out var customerId)
                ? customerId
                : Guid.Empty;
        }
    }
}
