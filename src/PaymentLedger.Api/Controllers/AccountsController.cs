using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentLedger.Api.Security;
using PaymentLedger.Application.Accounts;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Transactions;

namespace PaymentLedger.Api.Controllers;

[Route("api/v1")]
[Tags("Accounts")]
public sealed class AccountsController(
    IAccountService accountService,
    ITransactionQueryService transactionQueryService) : ApiControllerBase
{
    [HttpPost("customers/{customerId:guid}/accounts")]
    [Authorize(Policy = Policies.AccountOpening)]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Open(
        Guid customerId,
        OpenAccountRequest request,
        CancellationToken cancellationToken)
    {
        var result = await accountService.OpenAsync(customerId, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { accountId = result.Value.Id }, result.Value)
            : ToProblem(result.Error);
    }

    [HttpGet("customers/{customerId:guid}/accounts")]
    [Authorize(Policy = Policies.LedgerRead)]
    [ProducesResponseType<IReadOnlyList<AccountResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> ListByCustomer(Guid customerId, CancellationToken cancellationToken) =>
        OkOrProblem(await accountService.ListByCustomerAsync(customerId, cancellationToken));

    [HttpGet("accounts/recipient")]
    [Authorize(Policy = Policies.TransactionExecution)]
    [ProducesResponseType<RecipientResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> LookupRecipient([FromQuery] string? accountNumber, CancellationToken cancellationToken) =>
        OkOrProblem(await accountService.LookupRecipientAsync(accountNumber ?? string.Empty, cancellationToken));

    [HttpGet("accounts/{accountId:guid}")]
    [Authorize(Policy = Policies.LedgerRead)]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> GetById(Guid accountId, CancellationToken cancellationToken) =>
        OkOrProblem(await accountService.GetByIdAsync(accountId, cancellationToken));

    [HttpPut("accounts/{accountId:guid}/status")]
    [Authorize(Policy = Policies.CustomerManagement)]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> ChangeStatus(
        Guid accountId,
        ChangeAccountStatusRequest request,
        CancellationToken cancellationToken) =>
        OkOrProblem(await accountService.ChangeStatusAsync(accountId, request, cancellationToken));

    [HttpGet("accounts/{accountId:guid}/transactions")]
    [Authorize(Policy = Policies.LedgerRead)]
    [ProducesResponseType<PagedResult<TransactionHistoryItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> GetTransactionHistory(
        Guid accountId,
        [FromQuery] TransactionHistoryQuery query,
        CancellationToken cancellationToken) =>
        OkOrProblem(await transactionQueryService.GetAccountHistoryAsync(accountId, query, cancellationToken));
}
