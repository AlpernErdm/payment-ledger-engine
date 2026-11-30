using PaymentLedger.Application.Common;

namespace PaymentLedger.Application.Transactions;

public interface ITransactionQueries
{
    Task<TransactionResponse?> GetByIdAsync(Guid transactionId, CancellationToken cancellationToken);

    Task<TransactionResponse?> GetByReferenceAsync(string referenceNumber, CancellationToken cancellationToken);

    Task<PagedResult<TransactionHistoryItem>> GetAccountHistoryAsync(
        Guid accountId,
        TransactionHistoryQuery query,
        CancellationToken cancellationToken);
}
