using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Transactions;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Infrastructure.Persistence.Queries;

internal sealed class TransactionQueries(LedgerDbContext dbContext) : ITransactionQueries
{
    public Task<TransactionResponse?> GetByIdAsync(Guid transactionId, CancellationToken cancellationToken) =>
        dbContext.Transactions
            .AsNoTracking()
            .Where(transaction => transaction.Id == transactionId)
            .Select(TransactionMappings.Projection)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<TransactionResponse?> GetByReferenceAsync(string referenceNumber, CancellationToken cancellationToken) =>
        dbContext.Transactions
            .AsNoTracking()
            .Where(transaction => transaction.ReferenceNumber == referenceNumber)
            .Select(TransactionMappings.Projection)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<TransactionHistoryItem>> GetAccountHistoryAsync(
        Guid accountId,
        TransactionHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var history = ApplyFilters(
            dbContext.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.SourceAccountId == accountId || transaction.DestinationAccountId == accountId),
            query);

        var totalCount = await history.LongCountAsync(cancellationToken);
        var items = await ApplySorting(history, query)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .Select(transaction => new TransactionHistoryItem(
                transaction.Id,
                transaction.ReferenceNumber,
                transaction.Type,
                transaction.Status,
                transaction.DestinationAccountId == accountId ? EntryDirection.Credit : EntryDirection.Debit,
                transaction.Amount,
                transaction.Currency,
                transaction.DestinationAccountId == accountId ? transaction.SourceAccountId : transaction.DestinationAccountId,
                transaction.Description,
                transaction.FailureCode,
                transaction.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<TransactionHistoryItem>(items, query.Page, query.PageSize, totalCount);
    }

    private static IQueryable<Transaction> ApplyFilters(IQueryable<Transaction> transactions, TransactionHistoryQuery query)
    {
        if (query.From is { } from)
        {
            var fromUtc = from.ToUniversalTime();
            transactions = transactions.Where(transaction => transaction.CreatedAt >= fromUtc);
        }

        if (query.To is { } to)
        {
            var toUtc = to.ToUniversalTime();
            transactions = transactions.Where(transaction => transaction.CreatedAt < toUtc);
        }

        if (query.Type is { } type)
        {
            transactions = transactions.Where(transaction => transaction.Type == type);
        }

        if (query.Status is { } status)
        {
            transactions = transactions.Where(transaction => transaction.Status == status);
        }

        if (query.MinAmount is { } minAmount)
        {
            transactions = transactions.Where(transaction => transaction.Amount >= minAmount);
        }

        if (query.MaxAmount is { } maxAmount)
        {
            transactions = transactions.Where(transaction => transaction.Amount <= maxAmount);
        }

        return transactions;
    }

    private static IOrderedQueryable<Transaction> ApplySorting(IQueryable<Transaction> transactions, TransactionHistoryQuery query) =>
        (query.SortBy, query.SortDirection) switch
        {
            (TransactionSortField.Amount, SortDirection.Asc) =>
                transactions.OrderBy(transaction => transaction.Amount).ThenBy(transaction => transaction.Id),
            (TransactionSortField.Amount, _) =>
                transactions.OrderByDescending(transaction => transaction.Amount).ThenByDescending(transaction => transaction.Id),
            (_, SortDirection.Asc) =>
                transactions.OrderBy(transaction => transaction.CreatedAt).ThenBy(transaction => transaction.Id),
            _ =>
                transactions.OrderByDescending(transaction => transaction.CreatedAt).ThenByDescending(transaction => transaction.Id),
        };
}
