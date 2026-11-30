using System.Linq.Expressions;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Application.Transactions;

public static class TransactionMappings
{
    public static readonly Expression<Func<Transaction, TransactionResponse>> Projection = transaction => new TransactionResponse(
        transaction.Id,
        transaction.ReferenceNumber,
        transaction.Type,
        transaction.Status,
        transaction.Amount,
        transaction.Currency,
        transaction.SourceAccountId,
        transaction.DestinationAccountId,
        transaction.Description,
        transaction.FailureCode,
        transaction.FailureReason,
        transaction.CreatedAt,
        transaction.ProcessedAt,
        transaction.LedgerEntries
            .OrderBy(entry => entry.Id)
            .Select(entry => new LedgerEntryResponse(
                entry.Id,
                entry.AccountId,
                entry.Direction,
                entry.Amount,
                entry.BalanceAfter,
                entry.CreatedAt))
            .ToList());

    private static readonly Func<Transaction, TransactionResponse> CompiledProjection = Projection.Compile();

    public static TransactionResponse ToResponse(this Transaction transaction) => CompiledProjection(transaction);
}
