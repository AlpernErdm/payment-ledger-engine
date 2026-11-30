using System.Net;
using PaymentLedger.Application.Reports;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;
using PaymentLedger.IntegrationTests.Infrastructure;

namespace PaymentLedger.IntegrationTests;

[Collection(LedgerApiCollection.Name)]
public sealed class ReportTests(LedgerApiFactory factory)
{
    [Fact]
    public async Task Statement_ComputesOpeningAndClosingBalanceForTheRequestedRange()
    {
        var client = await factory.CreateLedgerClientAsync();
        var auditor = await factory.CreateLedgerClientAsync(LedgerApiFactory.AuditorRole);
        var account = await client.CreateAccountAsync(initialBalance: 100m);
        var from = await BoundaryAsync();
        await client.DepositAsync(account.Id, 50m);
        await client.WithdrawAsync(account.Id, 30m);
        await client.WithdrawAsync(account.Id, 9_999m);
        var to = await BoundaryAsync();

        var statement = await auditor.GetAsync<AccountStatementReport>(
            $"/api/v1/reports/accounts/{account.Id}/statement?from={Encode(from)}&to={Encode(to)}&pageSize=1");

        statement.OpeningBalance.ShouldBe(100m);
        statement.TotalCredits.ShouldBe(50m);
        statement.TotalDebits.ShouldBe(30m);
        statement.ClosingBalance.ShouldBe(120m);
        statement.EntryCount.ShouldBe(2);
        statement.Lines.TotalPages.ShouldBe(2);
        statement.Lines.Items.ShouldHaveSingleItem().BalanceAfter.ShouldBe(150m);
        statement.ClosingBalance.ShouldBe((await client.GetAccountAsync(account.Id)).Balance);
    }

    [Fact]
    public async Task Statistics_ReportSuccessAndFailureCountsPerType()
    {
        var client = await factory.CreateLedgerClientAsync();
        var auditor = await factory.CreateLedgerClientAsync(LedgerApiFactory.AuditorRole);
        var account = await client.CreateAccountAsync(initialBalance: 100m);
        await client.WithdrawAsync(account.Id, 40m);
        await client.WithdrawAsync(account.Id, 500m);
        await client.WithdrawAsync(account.Id, 600m);

        var statistics = await auditor.GetAsync<TransactionStatisticsReport>($"/api/v1/reports/statistics?accountId={account.Id}");

        statistics.TotalCount.ShouldBe(4);
        statistics.CompletedCount.ShouldBe(2);
        statistics.FailedCount.ShouldBe(2);
        statistics.SuccessRate.ShouldBe(50m);
        statistics.ByType.Single(type => type.Type == TransactionType.Withdrawal)
            .ShouldBe(new TransactionTypeStatistics(TransactionType.Withdrawal, 3, 1, 2));
        statistics.TopFailureReasons.ShouldHaveSingleItem().ShouldBe(new FailureReasonCount("INSUFFICIENT_FUNDS", 2));
    }

    [Fact]
    public async Task Periodic_AggregatesAmountsPerBucketAndCurrency()
    {
        var client = await factory.CreateLedgerClientAsync();
        var auditor = await factory.CreateLedgerClientAsync(LedgerApiFactory.AuditorRole);
        var account = await client.CreateAccountAsync(initialBalance: 300m);
        var other = await client.CreateAccountAsync();
        await client.TransferAsync(account.Id, other.Id, 120m);
        await client.WithdrawAsync(account.Id, 80m);

        foreach (var period in Enum.GetValues<ReportPeriod>())
        {
            var report = await auditor.GetAsync<PeriodicReport>($"/api/v1/reports/periodic?period={period}&accountId={account.Id}");

            report.Period.ShouldBe(period);
            report.Rows.ShouldAllBe(row => row.Currency == Currency.TRY);
            report.Rows.Sum(row => row.DepositAmount).ShouldBe(300m);
            report.Rows.Sum(row => row.TransferAmount).ShouldBe(120m);
            report.Rows.Sum(row => row.WithdrawalAmount).ShouldBe(80m);
            report.Rows.Sum(row => row.TransactionCount).ShouldBe(3);
        }
    }

    [Fact]
    public async Task CashFlow_SumsInflowAndOutflowPerCurrencyWithinTheRange()
    {
        var client = await factory.CreateLedgerClientAsync();
        var auditor = await factory.CreateLedgerClientAsync(LedgerApiFactory.AuditorRole);
        var from = await BoundaryAsync();
        var euro = await client.CreateAccountAsync(initialBalance: 1_000m, Currency.EUR);
        var otherEuro = await client.CreateAccountAsync(currency: Currency.EUR);
        await client.WithdrawAsync(euro.Id, 250m);
        await client.TransferAsync(euro.Id, otherEuro.Id, 100m);
        await client.WithdrawAsync(euro.Id, 50_000m);
        var to = await BoundaryAsync();

        var report = await auditor.GetAsync<CashFlowReport>($"/api/v1/reports/cash-flow?from={Encode(from)}&to={Encode(to)}");

        var euroFlow = report.Currencies.ShouldHaveSingleItem();
        euroFlow.Currency.ShouldBe(Currency.EUR);
        euroFlow.TotalInflow.ShouldBe(1_000m);
        euroFlow.TotalOutflow.ShouldBe(250m);
        euroFlow.NetFlow.ShouldBe(750m);
        euroFlow.TransferVolume.ShouldBe(100m);
        euroFlow.WithdrawalCount.ShouldBe(1);
    }

    [Fact]
    public async Task Reports_RejectRangesLongerThanOneYear()
    {
        var auditor = await factory.CreateLedgerClientAsync(LedgerApiFactory.AuditorRole);
        var to = DateTimeOffset.UtcNow;

        var response = await auditor.Http.GetAsync(
            new Uri($"/api/v1/reports/cash-flow?from={Encode(to.AddDays(-400))}&to={Encode(to)}", UriKind.Relative));

        (await response.ReadProblemAsync(HttpStatusCode.BadRequest)).Code().ShouldBe("VALIDATION_FAILED");
    }

    private static async Task<DateTimeOffset> BoundaryAsync()
    {
        await Task.Delay(50);
        var boundary = DateTimeOffset.UtcNow;
        await Task.Delay(50);
        return boundary;
    }

    private static string Encode(DateTimeOffset value) => Uri.EscapeDataString(value.ToString("O"));
}
