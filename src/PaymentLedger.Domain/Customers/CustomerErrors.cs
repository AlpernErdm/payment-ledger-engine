using PaymentLedger.Domain.Common;

namespace PaymentLedger.Domain.Customers;

public static class CustomerErrors
{
    public static Error NotFound(Guid customerId) =>
        Error.NotFound("CUSTOMER_NOT_FOUND", $"Customer '{customerId}' was not found.");

    public static Error EmailAlreadyExists(string email) =>
        Error.Conflict("CUSTOMER_EMAIL_EXISTS", $"A customer with e-mail '{email}' already exists.");

    public static readonly Error NationalIdAlreadyExists =
        Error.Conflict("CUSTOMER_NATIONAL_ID_EXISTS", "A customer with the given national id already exists.");

    public static Error VersionMismatch(Guid customerId) =>
        Error.PreconditionFailed(
            "CUSTOMER_VERSION_MISMATCH",
            $"Customer '{customerId}' was modified by another request. Reload it and retry with the latest version.");
}
