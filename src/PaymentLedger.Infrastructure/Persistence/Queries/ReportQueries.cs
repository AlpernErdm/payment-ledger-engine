using Microsoft.EntityFrameworkCore;
using Npgsql;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Reports;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Infrastructure.Persistence.Queries;

internal sealed class ReportQueries(LedgerDbContext dbContext) : IReportQueries
{
    private const string AccountFilterToken = "{account_filter}";
    private const string PeriodToken = "{period}";
    private const string AccountFilter =
        "AND (t.source_account_id = @account_id OR t.destination_account_id = @account_id)";

    private const string CashFlowSql = """
        SELECT t.currency,
               COALESCE(SUM(t.amount) FILTER (WHERE t.type = 'Deposit'), 0)    AS total_inflow,
               COALESCE(SUM(t.amount) FILTER (WHERE t.type = 'Withdrawal'), 0) AS total_outflow,
               COALESCE(SUM(t.amount) FILTER (WHERE t.type = 'Transfer'), 0)   AS transfer_volume,
               COUNT(*) FILTER (WHERE t.type = 'Deposit')                      AS deposit_count,
               COUNT(*) FILTER (WHERE t.type = 'Withdrawal')                   AS withdrawal_count,
               COUNT(*) FILTER (WHERE t.type = 'Transfer')                     AS transfer_count
        FROM transactions t
        WHERE t.status = 'Completed'
          AND t.created_at >= @from AND t.created_at < @to
        GROUP BY t.currency
        ORDER BY t.currency
        """;

    private const string PeriodicSql = """
        SELECT date_trunc('{period}', t.created_at, 'UTC')                                                AS period_start,
               t.currency,
               COUNT(*)                                                                                     AS transaction_count,
               COUNT(*) FILTER (WHERE t.status = 'Completed')                                               AS completed_count,
               COUNT(*) FILTER (WHERE t.status = 'Failed')                                                  AS failed_count,
               COALESCE(SUM(t.amount) FILTER (WHERE t.status = 'Completed' AND t.type = 'Deposit'), 0)    AS deposit_amount,
               COALESCE(SUM(t.amount) FILTER (WHERE t.status = 'Completed' AND t.type = 'Withdrawal'), 0) AS withdrawal_amount,
               COALESCE(SUM(t.amount) FILTER (WHERE t.status = 'Completed' AND t.type = 'Transfer'), 0)   AS transfer_amount
        FROM transactions t
        WHERE t.created_at >= @from AND t.created_at < @to
          {account_filter}
        GROUP BY 1, 2
        ORDER BY 1, 2
        """;

    private const string TransactionCountsSql = """
        SELECT t.type, t.status, COUNT(*) AS transaction_count
        FROM transactions t
        WHERE t.created_at >= @from AND t.created_at < @to
          {account_filter}
        GROUP BY t.type, t.status
        """;

    private const string TopFailureReasonsSql = """
        SELECT t.failure_code, COUNT(*) AS failure_count
        FROM transactions t
        WHERE t.status = 'Failed'
          AND t.created_at >= @from AND t.created_at < @to
          {account_filter}
        GROUP BY t.failure_code
        ORDER BY failure_count DESC, t.failure_code
        LIMIT @limit
        """;

    private const string StatementSummarySql = """
        SELECT a.id,
               a.account_number,
               a.currency,
               COALESCE((SELECT opening.balance_after
                         FROM ledger_entries opening
                         WHERE opening.account_id = a.id AND opening.created_at < @from
                         ORDER BY opening.created_at DESC, opening.id DESC
                         LIMIT 1), 0)                                         AS opening_balance,
               COALESCE(SUM(e.amount) FILTER (WHERE e.direction = 'Credit'), 0) AS total_credits,
               COALESCE(SUM(e.amount) FILTER (WHERE e.direction = 'Debit'), 0)  AS total_debits,
               COUNT(e.id)                                                    AS entry_count
        FROM accounts a
        LEFT JOIN ledger_entries e
               ON e.account_id = a.id AND e.created_at >= @from AND e.created_at < @to
        WHERE a.id = @account_id
        GROUP BY a.id
        """;

    public Task<IReadOnlyList<CurrencyCashFlow>> GetCashFlowAsync(DateRange range, CancellationToken cancellationToken) =>
        dbContext.QueryAsync(
            CashFlowSql,
            RangeParameters(range),
            reader => new CurrencyCashFlow(
                reader.GetEnum<Currency>("currency"),
                reader.Get<decimal>("total_inflow"),
                reader.Get<decimal>("total_outflow"),
                reader.Get<decimal>("transfer_volume"),
                reader.Get<long>("deposit_count"),
                reader.Get<long>("withdrawal_count"),
                reader.Get<long>("transfer_count")),
            cancellationToken);

    public Task<IReadOnlyList<PeriodicReportRow>> GetPeriodicAsync(
        DateRange range,
        ReportPeriod period,
        Guid? accountId,
        CancellationToken cancellationToken) =>
        dbContext.QueryAsync(
            WithAccountFilter(PeriodicSql, accountId).Replace(PeriodToken, ToDateTruncField(period), StringComparison.Ordinal),
            RangeParameters(range, accountId),
            reader => new PeriodicReportRow(
                reader.Get<DateTimeOffset>("period_start"),
                reader.GetEnum<Currency>("currency"),
                reader.Get<long>("transaction_count"),
                reader.Get<long>("completed_count"),
                reader.Get<long>("failed_count"),
                reader.Get<decimal>("deposit_amount"),
                reader.Get<decimal>("withdrawal_amount"),
                reader.Get<decimal>("transfer_amount")),
            cancellationToken);

    public Task<IReadOnlyList<TransactionCountRow>> GetTransactionCountsAsync(
        DateRange range,
        Guid? accountId,
        CancellationToken cancellationToken) =>
        dbContext.QueryAsync(
            WithAccountFilter(TransactionCountsSql, accountId),
            RangeParameters(range, accountId),
            reader => new TransactionCountRow(
                reader.GetEnum<TransactionType>("type"),
                reader.GetEnum<TransactionStatus>("status"),
                reader.Get<long>("transaction_count")),
            cancellationToken);

    public Task<IReadOnlyList<FailureReasonCount>> GetTopFailureReasonsAsync(
        DateRange range,
        Guid? accountId,
        int limit,
        CancellationToken cancellationToken) =>
        dbContext.QueryAsync(
            WithAccountFilter(TopFailureReasonsSql, accountId),
            [.. RangeParameters(range, accountId), new NpgsqlParameter("limit", limit)],
            reader => new FailureReasonCount(reader.Get<string>("failure_code"), reader.Get<long>("failure_count")),
            cancellationToken);

    public async Task<AccountStatementSummary?> GetStatementSummaryAsync(
        Guid accountId,
        DateRange range,
        CancellationToken cancellationToken)
    {
        var rows = await dbContext.QueryAsync(
            StatementSummarySql,
            RangeParameters(range, accountId),
            reader => new AccountStatementSummary(
                reader.Get<Guid>("id"),
                reader.Get<string>("account_number"),
                reader.GetEnum<Currency>("currency"),
                reader.Get<decimal>("opening_balance"),
                reader.Get<decimal>("total_credits"),
                reader.Get<decimal>("total_debits"),
                reader.Get<long>("entry_count")),
            cancellationToken);

        return rows.SingleOrDefault();
    }

    public async Task<IReadOnlyList<StatementLine>> GetStatementLinesAsync(
        Guid accountId,
        DateRange range,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        await (
                from entry in dbContext.LedgerEntries.AsNoTracking()
                join transaction in dbContext.Transactions.AsNoTracking() on entry.TransactionId equals transaction.Id
                where entry.AccountId == accountId && entry.CreatedAt >= range.From && entry.CreatedAt < range.To
                orderby entry.CreatedAt, entry.Id
                select new StatementLine(
                    entry.Id,
                    entry.TransactionId,
                    transaction.ReferenceNumber,
                    transaction.Type,
                    entry.Direction,
                    entry.Amount,
                    entry.BalanceAfter,
                    transaction.Description,
                    entry.CreatedAt))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

    private static string WithAccountFilter(string sql, Guid? accountId) =>
        sql.Replace(AccountFilterToken, accountId is null ? string.Empty : AccountFilter, StringComparison.Ordinal);

    private static string ToDateTruncField(ReportPeriod period) => period switch
    {
        ReportPeriod.Daily => "day",
        ReportPeriod.Weekly => "week",
        ReportPeriod.Monthly => "month",
        _ => throw new ArgumentOutOfRangeException(nameof(period), period, "Unsupported report period."),
    };

    private static List<NpgsqlParameter> RangeParameters(DateRange range, Guid? accountId = null)
    {
        var parameters = new List<NpgsqlParameter>
        {
            new("from", range.From.ToUniversalTime()),
            new("to", range.To.ToUniversalTime()),
        };

        if (accountId is not null)
        {
            parameters.Add(new NpgsqlParameter("account_id", accountId.Value));
        }

        return parameters;
    }
}
