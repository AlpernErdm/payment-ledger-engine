using Microsoft.Extensions.Logging;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Application.Transactions;

internal static partial class TransactionLog
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "{TransactionType} {ReferenceNumber} completed for {Amount} {Currency}")]
    public static partial void TransactionCompleted(
        this ILogger logger,
        TransactionType transactionType,
        string referenceNumber,
        decimal amount,
        Currency currency);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Warning,
        Message = "{TransactionType} {ReferenceNumber} failed with {FailureCode}")]
    public static partial void TransactionFailed(
        this ILogger logger,
        TransactionType transactionType,
        string referenceNumber,
        string? failureCode);

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Information,
        Message = "Idempotent replay of {ReferenceNumber} for key {IdempotencyKey}")]
    public static partial void IdempotentReplay(this ILogger logger, string referenceNumber, string? idempotencyKey);
}
