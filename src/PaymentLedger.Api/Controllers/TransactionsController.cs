using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PaymentLedger.Api.Infrastructure;
using PaymentLedger.Api.Security;
using PaymentLedger.Application.Transactions;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Api.Controllers;

[Route("api/v1/transactions")]
[Tags("Transactions")]
public sealed class TransactionsController(
    ITransactionService transactionService,
    ITransactionQueryService transactionQueryService) : ApiControllerBase
{
    public const string IdempotentReplayHeader = "Idempotent-Replayed";

    [HttpPost("deposits")]
    [Authorize(Policy = Policies.TransactionExecution)]
    [EnableRateLimiting(RateLimitPolicies.Transactions)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Deposit(
        DepositRequest request,
        [FromHeader(Name = IdempotencyKey.HeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken) =>
        ToActionResult(await transactionService.DepositAsync(request, idempotencyKey, cancellationToken));

    [HttpPost("withdrawals")]
    [Authorize(Policy = Policies.TransactionExecution)]
    [EnableRateLimiting(RateLimitPolicies.Transactions)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Withdraw(
        WithdrawalRequest request,
        [FromHeader(Name = IdempotencyKey.HeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken) =>
        ToActionResult(await transactionService.WithdrawAsync(request, idempotencyKey, cancellationToken));

    [HttpPost("transfers")]
    [Authorize(Policy = Policies.TransactionExecution)]
    [EnableRateLimiting(RateLimitPolicies.Transactions)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Transfer(
        TransferRequest request,
        [FromHeader(Name = IdempotencyKey.HeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken) =>
        ToActionResult(await transactionService.TransferAsync(request, idempotencyKey, cancellationToken));

    [HttpGet("{transactionId:guid}")]
    [Authorize(Policy = Policies.LedgerRead)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> GetById(Guid transactionId, CancellationToken cancellationToken) =>
        OkOrProblem(await transactionQueryService.GetByIdAsync(transactionId, cancellationToken));

    [HttpGet("by-reference/{referenceNumber}")]
    [Authorize(Policy = Policies.LedgerRead)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> GetByReference(string referenceNumber, CancellationToken cancellationToken) =>
        OkOrProblem(await transactionQueryService.GetByReferenceAsync(referenceNumber, cancellationToken));

    private IActionResult ToActionResult(Result<TransactionOutcome> result)
    {
        if (result.IsFailure)
        {
            return ToProblem(result.Error);
        }

        var (transaction, isReplay) = result.Value;
        if (isReplay)
        {
            Response.Headers[IdempotentReplayHeader] = "true";
        }

        if (transaction.Status == TransactionStatus.Failed)
        {
            var problem = CreateProblem(
                StatusCodes.Status422UnprocessableEntity,
                transaction.FailureCode ?? "TRANSACTION_FAILED",
                "Transaction failed",
                transaction.FailureReason);
            ((ProblemDetails)problem.Value!).Extensions["transaction"] = transaction;
            return problem;
        }

        return isReplay
            ? Ok(transaction)
            : CreatedAtAction(nameof(GetById), new { transactionId = transaction.Id }, transaction);
    }
}
