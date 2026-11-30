using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Application.Reports;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Transactions;
using PaymentLedger.UnitTests.Application.Fakes;
using PaymentLedger.UnitTests.Domain;

namespace PaymentLedger.UnitTests.Application;

public sealed class ReportServiceTests
{
    private readonly IReportQueries _queries = Substitute.For<IReportQueries>();
    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly ReportService _service;

    public ReportServiceTests()
    {
        _service = new ReportService(
            _queries,
            _accounts,
            new DateRangeValidator(),
            new PeriodicReportQueryValidator(),
            new AccountStatementQueryValidator(),
            new AccessGuard(FakeCurrentUser.Staff(), _accounts),
            new FakeTimeProvider(DomainTestData.Now));
    }

    [Fact]
    public void BuildStatistics_ComputesTotalsSuccessRateAndPerTypeBreakdown()
    {
        var range = new DateRange(DomainTestData.Now.AddDays(-1), DomainTestData.Now);
        TransactionCountRow[] counts =
        [
            new(TransactionType.Deposit, TransactionStatus.Completed, 5),
            new(TransactionType.Transfer, TransactionStatus.Completed, 2),
            new(TransactionType.Transfer, TransactionStatus.Failed, 1),
            new(TransactionType.Withdrawal, TransactionStatus.Failed, 2),
        ];

        var report = ReportService.BuildStatistics(range, accountId: null, counts, []);

        report.TotalCount.ShouldBe(10);
        report.CompletedCount.ShouldBe(7);
        report.FailedCount.ShouldBe(3);
        report.SuccessRate.ShouldBe(70.00m);
        report.ByType.Single(type => type.Type == TransactionType.Transfer)
            .ShouldBe(new TransactionTypeStatistics(TransactionType.Transfer, 3, 2, 1));
        report.ByType.Count.ShouldBe(Enum.GetValues<TransactionType>().Length);
    }

    [Fact]
    public void BuildStatistics_WithoutFinalizedTransactions_ReportsZeroSuccessRate()
    {
        var range = new DateRange(DomainTestData.Now.AddDays(-1), DomainTestData.Now);

        var report = ReportService.BuildStatistics(range, accountId: null, [], []);

        report.SuccessRate.ShouldBe(0m);
        report.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task CashFlow_WithoutRange_DefaultsToLastThirtyDays()
    {
        _queries.GetCashFlowAsync(Arg.Any<DateRange>(), Arg.Any<CancellationToken>()).Returns([]);

        var result = await _service.GetCashFlowAsync(new ReportRangeQuery(), default);

        result.Value.To.ShouldBe(DomainTestData.Now);
        result.Value.From.ShouldBe(DomainTestData.Now - DateRange.DefaultSpan);
    }

    [Fact]
    public async Task CashFlow_WithRangeLongerThanAllowed_ReturnsValidationError()
    {
        var query = new ReportRangeQuery { From = DomainTestData.Now.AddDays(-400), To = DomainTestData.Now };

        var result = await _service.GetCashFlowAsync(query, default);

        result.Error.ShouldBeOfType<ValidationError>();
        await _queries.DidNotReceive().GetCashFlowAsync(Arg.Any<DateRange>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Periodic_ForUnknownAccount_ReturnsNotFound()
    {
        var query = new PeriodicReportQuery { AccountId = Guid.NewGuid(), Period = ReportPeriod.Weekly };

        var result = await _service.GetPeriodicReportAsync(query, default);

        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Statement_UsesSummaryCountForPagingAndComputesClosingBalance()
    {
        var accountId = Guid.NewGuid();
        _queries.GetStatementSummaryAsync(Arg.Is(accountId), Arg.Any<DateRange>(), Arg.Any<CancellationToken>())
            .Returns(new AccountStatementSummary(accountId, "4000000000000002", Currency.TRY, 100m, 50m, 30m, 120));
        _queries.GetStatementLinesAsync(Arg.Is(accountId), Arg.Any<DateRange>(), Arg.Is(2), Arg.Is(50), Arg.Any<CancellationToken>()).Returns([]);

        var result = await _service.GetAccountStatementAsync(accountId, new AccountStatementQuery { Page = 2 }, default);

        result.Value.ClosingBalance.ShouldBe(120m);
        result.Value.Lines.TotalCount.ShouldBe(120);
        result.Value.Lines.TotalPages.ShouldBe(3);
    }
}
