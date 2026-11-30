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
    IValidator<TransactionHistoryQuery> historyValidator,
    AccessGuard accessGuard) : ITransactionQueryService
{
    public async Task<Result<TransactionResponse>> GetByIdAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var transaction = await transactionQueries.GetByIdAsync(transactionId, cancellationToken);
        return await IsVisibleAsync(transaction, cancellationToken)
            ? await RedactForCustomerAsync(transaction!, cancellationToken)
            : TransactionErrors.NotFound(transactionId);
    }

    public async Task<Result<TransactionResponse>> GetByReferenceAsync(
        string referenceNumber,
        CancellationToken cancellationToken)
    {
        var transaction = await transactionQueries.GetByReferenceAsync(referenceNumber.Trim(), cancellationToken);
        return await IsVisibleAsync(transaction, cancellationToken)
            ? await RedactForCustomerAsync(transaction!, cancellationToken)
            : TransactionErrors.NotFoundByReference(referenceNumber);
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

        if (!await accounts.ExistsAsync(accountId, cancellationToken) || !await accessGuard.CanAccessAccountAsync(accountId, cancellationToken))
        {
            return AccountErrors.NotFound(accountId);
        }

        return await transactionQueries.GetAccountHistoryAsync(accountId, query, cancellationToken);
    }

    private async Task<bool> IsVisibleAsync(TransactionResponse? transaction, CancellationToken cancellationToken) =>
        transaction is not null
        && await accessGuard.CanAccessAnyAccountAsync([transaction.SourceAccountId, transaction.DestinationAccountId], cancellationToken);

    private async Task<TransactionResponse> RedactForCustomerAsync(TransactionResponse transaction, CancellationToken cancellationToken)
    {
        if (!accessGuard.IsCustomer)
        {
            return transaction;
        }

        var ownEntries = new List<LedgerEntryResponse>();
        foreach (var entry in transaction.LedgerEntries)
        {
            if (await accessGuard.CanAccessAccountAsync(entry.AccountId, cancellationToken))
            {
                ownEntries.Add(entry);
            }
        }

        return transaction with { LedgerEntries = ownEntries };
    }
}
