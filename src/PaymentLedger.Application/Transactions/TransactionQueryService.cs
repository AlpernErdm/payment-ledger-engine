using FluentValidation;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Common;

namespace PaymentLedger.Application.Transactions;

public interface ITransactionQueryService
{
    Task<Result<TransactionResponse>> GetByIdAsync(Guid transactionId, CancellationToken cancellationToken);

    Task<Result<TransactionResponse>> GetByReferenceAsync(string referenceNumber, CancellationToken cancellationToken);

    Task<Result<PagedResult<TransactionHistoryItem>>> GetAccountHistoryAsync(
        Guid accountId,
        TransactionHistoryQuery query,
        CancellationToken cancellationToken);
}

internal sealed class TransactionQueryService(
    ITransactionQueries transactionQueries,
    IAccountRepository accounts,
    IValidator<TransactionHistoryQuery> historyValidator) : ITransactionQueryService
{
    public async Task<Result<TransactionResponse>> GetByIdAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var transaction = await transactionQueries.GetByIdAsync(transactionId, cancellationToken);
        return transaction is null ? TransactionErrors.NotFound(transactionId) : transaction;
    }

    public async Task<Result<TransactionResponse>> GetByReferenceAsync(
        string referenceNumber,
        CancellationToken cancellationToken)
    {
        var transaction = await transactionQueries.GetByReferenceAsync(referenceNumber.Trim(), cancellationToken);
        return transaction is null ? TransactionErrors.NotFoundByReference(referenceNumber) : transaction;
    }

    public async Task<Result<PagedResult<TransactionHistoryItem>>> GetAccountHistoryAsync(
        Guid accountId,
        TransactionHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var validation = await historyValidator.ValidateToResultAsync(query, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        if (!await accounts.ExistsAsync(accountId, cancellationToken))
        {
            return AccountErrors.NotFound(accountId);
        }

        return await transactionQueries.GetAccountHistoryAsync(accountId, query, cancellationToken);
    }
}
