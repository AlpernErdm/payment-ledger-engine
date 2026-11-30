using FluentValidation;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Application.Reports;

public interface IReportService
{
    Task<Result<CashFlowReport>> GetCashFlowAsync(ReportRangeQuery query, CancellationToken cancellationToken);

    Task<Result<PeriodicReport>> GetPeriodicReportAsync(PeriodicReportQuery query, CancellationToken cancellationToken);

    Task<Result<TransactionStatisticsReport>> GetStatisticsAsync(
        TransactionStatisticsQuery query,
        CancellationToken cancellationToken);

    Task<Result<AccountStatementReport>> GetAccountStatementAsync(
        Guid accountId,
        AccountStatementQuery query,
        CancellationToken cancellationToken);
}

internal sealed class ReportService(
    IReportQueries reportQueries,
    IAccountRepository accounts,
    IValidator<DateRange> rangeValidator,
    IValidator<PeriodicReportQuery> periodicValidator,
    IValidator<AccountStatementQuery> statementValidator,
    AccessGuard accessGuard,
    TimeProvider timeProvider) : IReportService
{
    public const int TopFailureReasonLimit = 10;

    public async Task<Result<CashFlowReport>> GetCashFlowAsync(ReportRangeQuery query, CancellationToken cancellationToken)
    {
        var range = await ResolveRangeAsync(query, cancellationToken);
        if (range.IsFailure)
        {
            return range.Error;
        }

        var currencies = await reportQueries.GetCashFlowAsync(range.Value, cancellationToken);
        return new CashFlowReport(range.Value.From, range.Value.To, currencies);
    }

    public async Task<Result<PeriodicReport>> GetPeriodicReportAsync(
        PeriodicReportQuery query,
        CancellationToken cancellationToken)
    {
        var validation = await periodicValidator.ValidateToResultAsync(query, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        var range = await ResolveRangeAsync(query, cancellationToken);
        if (range.IsFailure)
        {
            return range.Error;
        }

        var accountCheck = await EnsureAccountExistsAsync(query.AccountId, cancellationToken);
        if (accountCheck.IsFailure)
        {
            return accountCheck.Error;
        }

        var rows = await reportQueries.GetPeriodicAsync(range.Value, query.Period, query.AccountId, cancellationToken);
        return new PeriodicReport(query.Period, range.Value.From, range.Value.To, query.AccountId, rows);
    }

    public async Task<Result<TransactionStatisticsReport>> GetStatisticsAsync(
        TransactionStatisticsQuery query,
        CancellationToken cancellationToken)
    {
        var range = await ResolveRangeAsync(query, cancellationToken);
        if (range.IsFailure)
        {
            return range.Error;
        }

        var accountCheck = await EnsureAccountExistsAsync(query.AccountId, cancellationToken);
        if (accountCheck.IsFailure)
        {
            return accountCheck.Error;
        }

        var counts = await reportQueries.GetTransactionCountsAsync(range.Value, query.AccountId, cancellationToken);
        var failureReasons = await reportQueries.GetTopFailureReasonsAsync(
            range.Value,
            query.AccountId,
            TopFailureReasonLimit,
            cancellationToken);

        return BuildStatistics(range.Value, query.AccountId, counts, failureReasons);
    }

    public async Task<Result<AccountStatementReport>> GetAccountStatementAsync(
        Guid accountId,
        AccountStatementQuery query,
        CancellationToken cancellationToken)
    {
        var validation = await statementValidator.ValidateToResultAsync(query, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        var range = await ResolveRangeAsync(query, cancellationToken);
        if (range.IsFailure)
        {
            return range.Error;
        }

        var summary = await accessGuard.CanAccessAccountAsync(accountId, cancellationToken)
            ? await reportQueries.GetStatementSummaryAsync(accountId, range.Value, cancellationToken)
            : null;
        if (summary is null)
        {
            return AccountErrors.NotFound(accountId);
        }

        var lines = await reportQueries.GetStatementLinesAsync(
            accountId,
            range.Value,
            query.Page,
            query.PageSize,
            cancellationToken);

        return new AccountStatementReport(
            summary.AccountId,
            summary.AccountNumber,
            summary.Currency,
            range.Value.From,
            range.Value.To,
            summary.OpeningBalance,
            summary.TotalCredits,
            summary.TotalDebits,
            summary.EntryCount,
            new PagedResult<StatementLine>(lines, query.Page, query.PageSize, summary.EntryCount));
    }

    internal static TransactionStatisticsReport BuildStatistics(
        DateRange range,
        Guid? accountId,
        IReadOnlyList<TransactionCountRow> counts,
        IReadOnlyList<FailureReasonCount> failureReasons)
    {
        long CountWhere(Func<TransactionCountRow, bool> predicate) => counts.Where(predicate).Sum(row => row.Count);

        var completed = CountWhere(row => row.Status == TransactionStatus.Completed);
        var failed = CountWhere(row => row.Status == TransactionStatus.Failed);
        var pending = CountWhere(row => row.Status == TransactionStatus.Pending);
        var finalized = completed + failed;
        var successRate = finalized == 0 ? 0m : Math.Round(completed * 100m / finalized, 2);

        var byType = Enum.GetValues<TransactionType>()
            .Select(type => new TransactionTypeStatistics(
                type,
                CountWhere(row => row.Type == type),
                CountWhere(row => row.Type == type && row.Status == TransactionStatus.Completed),
                CountWhere(row => row.Type == type && row.Status == TransactionStatus.Failed)))
            .ToList();

        return new TransactionStatisticsReport(
            range.From,
            range.To,
            accountId,
            completed + failed + pending,
            completed,
            failed,
            pending,
            successRate,
            byType,
            failureReasons);
    }

    private async Task<Result<DateRange>> ResolveRangeAsync(ReportRangeQuery query, CancellationToken cancellationToken)
    {
        var range = DateRange.Resolve(query.From, query.To, timeProvider.GetUtcNow());
        var validation = await rangeValidator.ValidateToResultAsync(range, cancellationToken);
        return validation.IsFailure ? validation.Error : range;
    }

    private async Task<Result> EnsureAccountExistsAsync(Guid? accountId, CancellationToken cancellationToken)
    {
        if (accountId is null || await accounts.ExistsAsync(accountId.Value, cancellationToken))
        {
            return Result.Success();
        }

        return AccountErrors.NotFound(accountId.Value);
    }
}
