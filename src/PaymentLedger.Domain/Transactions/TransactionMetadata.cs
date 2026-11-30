namespace PaymentLedger.Domain.Transactions;

public sealed record TransactionMetadata(string ReferenceNumber, string? Description, string? IdempotencyKey);
