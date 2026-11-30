using PaymentLedger.Application.Common;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Application.Reports;

public enum ReportPeriod
{
    Daily,
    Weekly,
    Monthly,
}

public record ReportRangeQuery
{
    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }
}

public sealed record PeriodicReportQuery : ReportRangeQuery
{
    public ReportPeriod Period { get; init; } = ReportPeriod.Daily;

    public Guid? AccountId { get; init; }
}

public sealed record TransactionStatisticsQuery : ReportRangeQuery
{
    public Guid? AccountId { get; init; }
}

public sealed record AccountStatementQuery : ReportRangeQuery
{
    public const int DefaultPageSize = 50;

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = DefaultPageSize;
}

public sealed record CurrencyCashFlow(
    Currency Currency,
    decimal TotalInflow,
    decimal TotalOutflow,
    decimal TransferVolume,
    long DepositCount,
    long WithdrawalCount,
    long TransferCount)
{
    public decimal NetFlow => TotalInflow - TotalOutflow;
}

public sealed record CashFlowReport(DateTimeOffset From, DateTimeOffset To, IReadOnlyList<CurrencyCashFlow> Currencies);

public sealed record PeriodicReportRow(
    DateTimeOffset PeriodStart,
    Currency Currency,
    long TransactionCount,
    long CompletedCount,
    long FailedCount,
    decimal DepositAmount,
    decimal WithdrawalAmount,
    decimal TransferAmount);

public sealed record PeriodicReport(
    ReportPeriod Period,
    DateTimeOffset From,
    DateTimeOffset To,
    Guid? AccountId,
    IReadOnlyList<PeriodicReportRow> Rows);

public sealed record TransactionCountRow(TransactionType Type, TransactionStatus Status, long Count);

public sealed record FailureReasonCount(string FailureCode, long Count);

public sealed record TransactionTypeStatistics(TransactionType Type, long Total, long Completed, long Failed);

public sealed record TransactionStatisticsReport(
    DateTimeOffset From,
    DateTimeOffset To,
    Guid? AccountId,
    long TotalCount,
    long CompletedCount,
    long FailedCount,
    long PendingCount,
    decimal SuccessRate,
    IReadOnlyList<TransactionTypeStatistics> ByType,
    IReadOnlyList<FailureReasonCount> TopFailureReasons);

public sealed record AccountStatementSummary(
    Guid AccountId,
    string AccountNumber,
    Currency Currency,
    decimal OpeningBalance,
    decimal TotalCredits,
    decimal TotalDebits,
    long EntryCount);

public sealed record StatementLine(
    long EntryId,
    Guid TransactionId,
    string ReferenceNumber,
    TransactionType TransactionType,
    EntryDirection Direction,
    decimal Amount,
    decimal BalanceAfter,
    string? Description,
    DateTimeOffset CreatedAt);

public sealed record AccountStatementReport(
    Guid AccountId,
    string AccountNumber,
    Currency Currency,
    DateTimeOffset From,
    DateTimeOffset To,
    decimal OpeningBalance,
    decimal TotalCredits,
    decimal TotalDebits,
    long EntryCount,
    PagedResult<StatementLine> Lines)
{
    public decimal ClosingBalance => OpeningBalance + TotalCredits - TotalDebits;
}
