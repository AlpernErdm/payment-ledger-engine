using FluentValidation;
using Microsoft.Extensions.Logging;
using PaymentLedger.Application.Abstractions.Identifiers;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Accounts;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Application.Transactions;

public interface ITransactionService
{
    Task<Result<TransactionOutcome>> DepositAsync(
        DepositRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);

    Task<Result<TransactionOutcome>> WithdrawAsync(
        WithdrawalRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);

    Task<Result<TransactionOutcome>> TransferAsync(
        TransferRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);
}

internal sealed class TransactionService(
    IAccountRepository accounts,
    ITransactionRepository transactions,
    IUnitOfWork unitOfWork,
    ITransactionReferenceGenerator referenceGenerator,
    IValidator<DepositRequest> depositValidator,
    IValidator<WithdrawalRequest> withdrawalValidator,
    IValidator<TransferRequest> transferValidator,
    AccessGuard accessGuard,
    TimeProvider timeProvider,
    ILogger<TransactionService> logger) : ITransactionService
{
    public async Task<Result<TransactionOutcome>> DepositAsync(
        DepositRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var validation = await ValidateAsync(depositValidator, request, idempotencyKey, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        if (!await accessGuard.CanAccessAccountAsync(request.AccountId, cancellationToken))
        {
            return AccountErrors.NotFound(request.AccountId);
        }

        var movement = new DepositMovement(request.AccountId, request.Amount, request.Description);
        return await ExecuteAsync(movement, idempotencyKey, cancellationToken);
    }

    public async Task<Result<TransactionOutcome>> WithdrawAsync(
        WithdrawalRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var validation = await ValidateAsync(withdrawalValidator, request, idempotencyKey, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        if (!await accessGuard.CanAccessAccountAsync(request.AccountId, cancellationToken))
        {
            return AccountErrors.NotFound(request.AccountId);
        }

        var movement = new WithdrawalMovement(request.AccountId, request.Amount, request.Description);
        return await ExecuteAsync(movement, idempotencyKey, cancellationToken);
    }

    public async Task<Result<TransactionOutcome>> TransferAsync(
        TransferRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var validation = await ValidateAsync(transferValidator, request, idempotencyKey, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        if (!await accessGuard.CanAccessAccountAsync(request.SourceAccountId, cancellationToken))
        {
            return AccountErrors.NotFound(request.SourceAccountId);
        }

        var destination = await ResolveDestinationAsync(request, cancellationToken);
        if (destination.IsFailure)
        {
            return destination.Error;
        }

        var movement = new TransferMovement(request.SourceAccountId, destination.Value, request.Amount, request.Description);
        return await ExecuteAsync(movement, idempotencyKey, cancellationToken);
    }

    private async Task<Result<Guid>> ResolveDestinationAsync(TransferRequest request, CancellationToken cancellationToken)
    {
        if (request.DestinationAccountId is { } destinationId)
        {
            return destinationId;
        }

        var accountNumber = AccountNumberFormat.Normalize(request.DestinationAccountNumber);
        var resolved = await accounts.FindIdByNumberAsync(accountNumber, cancellationToken);
        if (resolved is null)
        {
            return AccountErrors.NotFoundByNumber(accountNumber);
        }

        return resolved == request.SourceAccountId
            ? ValidationError.For("destinationAccountNumber", "Source and destination accounts must be different.")
            : resolved.Value;
    }

    private static async Task<Result> ValidateAsync<TRequest>(
        IValidator<TRequest> validator,
        TRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (idempotencyKey is not null && !IdempotencyKey.IsValid(idempotencyKey))
        {
            return ValidationError.For(
                IdempotencyKey.HeaderName,
                $"The {IdempotencyKey.HeaderName} header must be 1-{IdempotencyKey.MaxLength} characters long and contain only letters, digits, '.', '_', ':' or '-'.");
        }

        return await validator.ValidateToResultAsync(request, cancellationToken);
    }

    private async Task<Result<TransactionOutcome>> ExecuteAsync(
        MoneyMovement movement,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        try
        {
            return await unitOfWork.ExecuteInTransactionAsync(
                token => ProcessAsync(movement, idempotencyKey, token),
                cancellationToken);
        }
        catch (UniqueConstraintViolationException) when (idempotencyKey is not null)
        {
            var concurrentDuplicate = await transactions.FindByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
            if (concurrentDuplicate is null)
            {
                throw;
            }

            return Replay(concurrentDuplicate, movement);
        }
    }

    private async Task<Result<TransactionOutcome>> ProcessAsync(
        MoneyMovement movement,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var lockedAccounts = await accounts.LockForUpdateAsync(movement.AccountIds, cancellationToken);

        if (idempotencyKey is not null)
        {
            var previous = await transactions.FindByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
            if (previous is not null)
            {
                return Replay(previous, movement);
            }
        }

        var missingAccountId = movement.AccountIds.FirstOrDefault(id => !lockedAccounts.ContainsKey(id));
        if (missingAccountId != Guid.Empty)
        {
            return AccountErrors.NotFound(missingAccountId);
        }

        var now = timeProvider.GetUtcNow();
        var metadata = new TransactionMetadata(
            referenceGenerator.Generate(now),
            NormalizeDescription(movement.Description),
            idempotencyKey);

        var transaction = movement.Execute(lockedAccounts, metadata, now);
        transactions.Add(transaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        LogOutcome(transaction);
        return new TransactionOutcome(transaction.ToResponse(), IsReplay: false);
    }

    private Result<TransactionOutcome> Replay(Transaction previous, MoneyMovement movement)
    {
        if (!movement.Describes(previous))
        {
            return TransactionErrors.IdempotencyKeyReused;
        }

        logger.IdempotentReplay(previous.ReferenceNumber, previous.IdempotencyKey);
        return new TransactionOutcome(previous.ToResponse(), IsReplay: true);
    }

    private void LogOutcome(Transaction transaction)
    {
        if (transaction.Status == TransactionStatus.Completed)
        {
            logger.TransactionCompleted(transaction.Type, transaction.ReferenceNumber, transaction.Amount, transaction.Currency);
        }
        else
        {
            logger.TransactionFailed(transaction.Type, transaction.ReferenceNumber, transaction.FailureCode);
        }
    }

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
