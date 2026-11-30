using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Infrastructure.Persistence.Repositories;

internal sealed class TransactionRepository(LedgerDbContext dbContext) : ITransactionRepository
{
    public Task<Transaction?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        dbContext.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.LedgerEntries)
            .SingleOrDefaultAsync(transaction => transaction.IdempotencyKey == idempotencyKey, cancellationToken);

    public void Add(Transaction transaction) => dbContext.Transactions.Add(transaction);
}
