namespace PaymentLedger.Application.Accounts;

public interface IAccountQueries
{
    Task<AccountResponse?> GetByIdAsync(Guid accountId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AccountResponse>> ListByCustomerAsync(Guid customerId, CancellationToken cancellationToken);

    Task<AccountHolder?> FindHolderByNumberAsync(string accountNumber, CancellationToken cancellationToken);
}
