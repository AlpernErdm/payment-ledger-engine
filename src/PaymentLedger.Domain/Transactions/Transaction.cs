using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Common;

namespace PaymentLedger.Domain.Transactions;

public sealed class Transaction
{
    private readonly List<LedgerEntry> _ledgerEntries = [];

    private Transaction()
    {
        ReferenceNumber = string.Empty;
    }

    private Transaction(
        TransactionType type,
        decimal amount,
        Currency currency,
        Guid? sourceAccountId,
        Guid? destinationAccountId,
        TransactionMetadata metadata,
        DateTimeOffset now)
    {
        MoneyRules.EnsureValidTransactionAmount(amount, nameof(amount));
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentException.ThrowIfNullOrWhiteSpace(metadata.ReferenceNumber);

        Id = Guid.CreateVersion7(now);
        ReferenceNumber = metadata.ReferenceNumber;
        Type = type;
        Status = TransactionStatus.Pending;
        Amount = amount;
        Currency = currency;
        SourceAccountId = sourceAccountId;
        DestinationAccountId = destinationAccountId;
        Description = metadata.Description;
        IdempotencyKey = metadata.IdempotencyKey;
        CreatedAt = now;
    }

    public Guid Id { get; private set; }

    public string ReferenceNumber { get; private set; }

    public TransactionType Type { get; private set; }

    public TransactionStatus Status { get; private set; }

    public decimal Amount { get; private set; }

    public Currency Currency { get; private set; }

    public Guid? SourceAccountId { get; private set; }

    public Guid? DestinationAccountId { get; private set; }

    public string? Description { get; private set; }

    public string? FailureCode { get; private set; }

    public string? FailureReason { get; private set; }

    public string? IdempotencyKey { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    public IReadOnlyCollection<LedgerEntry> LedgerEntries => _ledgerEntries.AsReadOnly();

    public static Transaction Deposit(Account destination, decimal amount, TransactionMetadata metadata, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(destination);

        var transaction = new Transaction(
            TransactionType.Deposit, amount, destination.Currency, null, destination.Id, metadata, now);
        transaction.Execute(source: null, destination, now);
        return transaction;
    }

    public static Transaction Withdraw(Account source, decimal amount, TransactionMetadata metadata, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(source);

        var transaction = new Transaction(
            TransactionType.Withdrawal, amount, source.Currency, source.Id, null, metadata, now);
        transaction.Execute(source, destination: null, now);
        return transaction;
    }

    public static Transaction Transfer(
        Account source,
        Account destination,
        decimal amount,
        TransactionMetadata metadata,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);

        if (source.Id == destination.Id)
        {
            throw new ArgumentException("Source and destination accounts must be different.", nameof(destination));
        }

        var transaction = new Transaction(
            TransactionType.Transfer, amount, source.Currency, source.Id, destination.Id, metadata, now);
        transaction.Execute(source, destination, now);
        return transaction;
    }

    private void Execute(Account? source, Account? destination, DateTimeOffset now)
    {
        var eligibility = CheckEligibility(source, destination);
        if (eligibility.IsFailure)
        {
            MarkFailed(eligibility.Error, now);
            return;
        }

        if (source is not null)
        {
            var balanceAfter = source.Debit(Amount, now);
            _ledgerEntries.Add(LedgerEntry.Debit(Id, source.Id, Amount, balanceAfter, now));
        }

        if (destination is not null)
        {
            var balanceAfter = destination.Credit(Amount, now);
            _ledgerEntries.Add(LedgerEntry.Credit(Id, destination.Id, Amount, balanceAfter, now));
        }

        MarkCompleted(now);
    }

    private Result CheckEligibility(Account? source, Account? destination)
    {
        var sourceCheck = source?.CanDebit(Amount, Currency) ?? Result.Success();
        if (sourceCheck.IsFailure)
        {
            return sourceCheck;
        }

        return destination?.CanCredit(Currency) ?? Result.Success();
    }

    private void MarkCompleted(DateTimeOffset now)
    {
        EnsurePending();
        Status = TransactionStatus.Completed;
        ProcessedAt = now;
    }

    private void MarkFailed(Error error, DateTimeOffset now)
    {
        EnsurePending();
        Status = TransactionStatus.Failed;
        FailureCode = error.Code;
        FailureReason = error.Message;
        ProcessedAt = now;
    }

    private void EnsurePending()
    {
        if (Status != TransactionStatus.Pending)
        {
            throw new InvalidOperationException($"Transaction {ReferenceNumber} is already {Status}.");
        }
    }
}
