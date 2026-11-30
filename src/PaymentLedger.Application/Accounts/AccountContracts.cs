using PaymentLedger.Domain.Accounts;

namespace PaymentLedger.Application.Accounts;

public sealed record OpenAccountRequest(Currency? Currency);

public sealed record ChangeAccountStatusRequest(AccountStatus? Status);

public sealed record AccountResponse(
    Guid Id,
    string AccountNumber,
    Guid CustomerId,
    Currency Currency,
    decimal Balance,
    AccountStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
