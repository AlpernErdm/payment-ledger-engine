using PaymentLedger.Domain.Common;

namespace PaymentLedger.Domain.Accounts;

public static class AccountErrors
{
    public const string InactiveCode = "ACCOUNT_INACTIVE";
    public const string InsufficientFundsCode = "INSUFFICIENT_FUNDS";
    public const string CurrencyMismatchCode = "CURRENCY_MISMATCH";

    public static Error NotFound(Guid accountId) =>
        Error.NotFound("ACCOUNT_NOT_FOUND", $"Account '{accountId}' was not found.");

    public static Error NotFoundByNumber(string accountNumber) =>
        Error.NotFound("ACCOUNT_NOT_FOUND", $"Account number '{accountNumber}' was not found.");

    public static Error Inactive(Guid accountId) =>
        Error.BusinessRule(InactiveCode, $"Account '{accountId}' is not active.");

    public static Error InsufficientFunds(Guid accountId) =>
        Error.BusinessRule(InsufficientFundsCode, $"Account '{accountId}' does not have sufficient funds.");

    public static Error CurrencyMismatch(Guid accountId, Currency accountCurrency, Currency transactionCurrency) =>
        Error.BusinessRule(
            CurrencyMismatchCode,
            $"Account '{accountId}' holds {accountCurrency} and cannot be used for a {transactionCurrency} transaction.");
}
