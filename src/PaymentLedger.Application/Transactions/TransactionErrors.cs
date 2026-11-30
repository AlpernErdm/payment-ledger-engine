using PaymentLedger.Domain.Common;

namespace PaymentLedger.Application.Transactions;

public static class TransactionErrors
{
    public const string IdempotencyKeyReusedCode = "IDEMPOTENCY_KEY_REUSED";

    public static readonly Error IdempotencyKeyReused = Error.BusinessRule(
        IdempotencyKeyReusedCode,
        "The Idempotency-Key has already been used for a different request payload.");

    public static Error NotFound(Guid transactionId) =>
        Error.NotFound("TRANSACTION_NOT_FOUND", $"Transaction '{transactionId}' was not found.");

    public static Error NotFoundByReference(string referenceNumber) =>
        Error.NotFound("TRANSACTION_NOT_FOUND", $"Transaction '{referenceNumber}' was not found.");
}
