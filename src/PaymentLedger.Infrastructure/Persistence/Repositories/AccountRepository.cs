using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Domain.Accounts;

namespace PaymentLedger.Infrastructure.Persistence.Repositories;

internal sealed class AccountRepository(LedgerDbContext dbContext) : IAccountRepository
{
    public Task<bool> ExistsAsync(Guid accountId, CancellationToken cancellationToken) =>
        dbContext.Accounts.AnyAsync(account => account.Id == accountId, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, Account>> LockForUpdateAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken)
    {
        var ids = accountIds.Distinct().ToArray();

        var lockedAccounts = await dbContext.Accounts
            .FromSql($"SELECT *, xmin FROM accounts WHERE id = ANY({ids}) ORDER BY id FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);

        return lockedAccounts.ToDictionary(account => account.Id);
    }

    public void Add(Account account) => dbContext.Accounts.Add(account);
}
