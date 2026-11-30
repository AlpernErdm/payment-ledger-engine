using PaymentLedger.Application.Common;

namespace PaymentLedger.Application.Reports;

public interface IReportQueries
{
    Task<IReadOnlyList<CurrencyCashFlow>> GetCashFlowAsync(DateRange range, CancellationToken cancellationToken);

    Task<IReadOnlyList<PeriodicReportRow>> GetPeriodicAsync(
        DateRange range,
        ReportPeriod period,
        Guid? accountId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<TransactionCountRow>> GetTransactionCountsAsync(
        DateRange range,
        Guid? accountId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<FailureReasonCount>> GetTopFailureReasonsAsync(
        DateRange range,
        Guid? accountId,
        int limit,
        CancellationToken cancellationToken);

    Task<AccountStatementSummary?> GetStatementSummaryAsync(
        Guid accountId,
        DateRange range,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<StatementLine>> GetStatementLinesAsync(
        Guid accountId,
        DateRange range,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
