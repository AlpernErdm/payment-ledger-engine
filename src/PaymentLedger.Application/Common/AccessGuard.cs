using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Abstractions.Security;

namespace PaymentLedger.Application.Common;

internal sealed class AccessGuard(ICurrentUser currentUser, IAccountRepository accounts)
{
    public bool IsCustomer => currentUser.CustomerId.HasValue;

    public bool CanAccessCustomer(Guid customerId) =>
        currentUser.CustomerId is not { } ownCustomerId || ownCustomerId == customerId;

    public async Task<bool> CanAccessAccountAsync(Guid accountId, CancellationToken cancellationToken) =>
        currentUser.CustomerId is not { } ownCustomerId
        || await accounts.IsOwnedByAsync(accountId, ownCustomerId, cancellationToken);

    public async Task<bool> CanAccessAnyAccountAsync(IEnumerable<Guid?> accountIds, CancellationToken cancellationToken)
    {
        if (currentUser.CustomerId is null)
        {
            return true;
        }

        foreach (var accountId in accountIds.OfType<Guid>())
        {
            if (await CanAccessAccountAsync(accountId, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }
}
