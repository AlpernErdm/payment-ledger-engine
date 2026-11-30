using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Application.Abstractions.Persistence;

public interface ITransactionRepository
{
    Task<Transaction?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);

    void Add(Transaction transaction);
}
