using PaymentLedger.Application.Common;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Application.Transactions;

public sealed record DepositRequest(Guid AccountId, decimal Amount, string? Description);

public sealed record WithdrawalRequest(Guid AccountId, decimal Amount, string? Description);

public sealed record TransferRequest(
    Guid SourceAccountId,
    Guid? DestinationAccountId,
    decimal Amount,
    string? Description,
    string? DestinationAccountNumber = null);

public sealed record LedgerEntryResponse(
    long Id,
    Guid AccountId,
    EntryDirection Direction,
    decimal Amount,
    decimal BalanceAfter,
    DateTimeOffset CreatedAt);

public sealed record TransactionResponse(
    Guid Id,
    string ReferenceNumber,
    TransactionType Type,
    TransactionStatus Status,
    decimal Amount,
    Currency Currency,
    Guid? SourceAccountId,
    Guid? DestinationAccountId,
    string? Description,
    string? FailureCode,
    string? FailureReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ProcessedAt,
    IReadOnlyList<LedgerEntryResponse> LedgerEntries);

public sealed record TransactionOutcome(TransactionResponse Transaction, bool IsReplay);

public enum TransactionSortField
{
    CreatedAt,
    Amount,
}

public sealed record TransactionHistoryQuery : PagedQuery
{
    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }

    public TransactionType? Type { get; init; }

    public TransactionStatus? Status { get; init; }

    public decimal? MinAmount { get; init; }

    public decimal? MaxAmount { get; init; }

    public TransactionSortField SortBy { get; init; } = TransactionSortField.CreatedAt;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
}

public sealed record TransactionHistoryItem(
    Guid Id,
    string ReferenceNumber,
    TransactionType Type,
    TransactionStatus Status,
    EntryDirection Direction,
    decimal Amount,
    Currency Currency,
    Guid? CounterpartyAccountId,
    string? Description,
    string? FailureCode,
    DateTimeOffset CreatedAt);
