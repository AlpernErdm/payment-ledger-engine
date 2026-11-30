using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Accounts;

namespace PaymentLedger.Infrastructure.Persistence.Queries;

internal sealed class AccountQueries(LedgerDbContext dbContext) : IAccountQueries
{
    public Task<AccountResponse?> GetByIdAsync(Guid accountId, CancellationToken cancellationToken) =>
        dbContext.Accounts
            .AsNoTracking()
            .Where(account => account.Id == accountId)
            .Select(AccountMappings.Projection)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<AccountResponse>> ListByCustomerAsync(
        Guid customerId,
        CancellationToken cancellationToken) =>
        await dbContext.Accounts
            .AsNoTracking()
            .Where(account => account.CustomerId == customerId)
            .OrderBy(account => account.CreatedAt)
            .Select(AccountMappings.Projection)
            .ToListAsync(cancellationToken);
}
