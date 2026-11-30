using PaymentLedger.Domain.Accounts;

namespace PaymentLedger.Application.Abstractions.Persistence;

public interface IAccountRepository
{
    Task<bool> ExistsAsync(Guid accountId, CancellationToken cancellationToken);

    Task<bool> IsOwnedByAsync(Guid accountId, Guid customerId, CancellationToken cancellationToken);

    Task<Guid?> FindIdByNumberAsync(string accountNumber, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, Account>> LockForUpdateAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken);

    void Add(Account account);
}
