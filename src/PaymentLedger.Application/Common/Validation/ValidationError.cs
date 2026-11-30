using PaymentLedger.Domain.Common;

namespace PaymentLedger.Application.Common.Validation;

public sealed record ValidationError(IReadOnlyDictionary<string, string[]> Failures)
    : Error(ValidationError.ErrorCode, "One or more validation errors occurred.", ErrorType.Validation)
{
    public const string ErrorCode = "VALIDATION_FAILED";

    public static ValidationError For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] });
}
