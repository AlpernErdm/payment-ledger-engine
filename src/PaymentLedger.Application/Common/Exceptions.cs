namespace PaymentLedger.Application.Common;

public sealed class UniqueConstraintViolationException(string? constraintName, Exception innerException)
    : Exception($"Unique constraint '{constraintName}' was violated.", innerException)
{
    public string? ConstraintName { get; } = constraintName;
}

public sealed class ConcurrencyConflictException(string message, Exception innerException)
    : Exception(message, innerException);
