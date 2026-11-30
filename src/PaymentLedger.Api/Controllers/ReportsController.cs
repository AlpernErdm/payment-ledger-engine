using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentLedger.Api.Security;
using PaymentLedger.Application.Reports;

namespace PaymentLedger.Api.Controllers;

[Route("api/v1/reports")]
[Tags("Reports")]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
public sealed class ReportsController(IReportService reportService) : ApiControllerBase
{
    [HttpGet("cash-flow")]
    [Authorize(Policy = Policies.Reporting)]
    [ProducesResponseType<CashFlowReport>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCashFlow([FromQuery] ReportRangeQuery query, CancellationToken cancellationToken) =>
        OkOrProblem(await reportService.GetCashFlowAsync(query, cancellationToken));

    [HttpGet("periodic")]
    [Authorize(Policy = Policies.Reporting)]
    [ProducesResponseType<PeriodicReport>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> GetPeriodic([FromQuery] PeriodicReportQuery query, CancellationToken cancellationToken) =>
        OkOrProblem(await reportService.GetPeriodicReportAsync(query, cancellationToken));

    [HttpGet("statistics")]
    [Authorize(Policy = Policies.Reporting)]
    [ProducesResponseType<TransactionStatisticsReport>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> GetStatistics(
        [FromQuery] TransactionStatisticsQuery query,
        CancellationToken cancellationToken) =>
        OkOrProblem(await reportService.GetStatisticsAsync(query, cancellationToken));

    [HttpGet("accounts/{accountId:guid}/statement")]
    [Authorize(Policy = Policies.StatementRead)]
    [ProducesResponseType<AccountStatementReport>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> GetAccountStatement(
        Guid accountId,
        [FromQuery] AccountStatementQuery query,
        CancellationToken cancellationToken) =>
        OkOrProblem(await reportService.GetAccountStatementAsync(accountId, query, cancellationToken));
}
