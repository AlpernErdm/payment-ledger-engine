using System.Linq.Expressions;
using PaymentLedger.Domain.Accounts;

namespace PaymentLedger.Application.Accounts;

public static class AccountMappings
{
    public static readonly Expression<Func<Account, AccountResponse>> Projection = account => new AccountResponse(
        account.Id,
        account.AccountNumber,
        account.CustomerId,
        account.Currency,
        account.Balance,
        account.Status,
        account.CreatedAt,
        account.UpdatedAt);

    private static readonly Func<Account, AccountResponse> CompiledProjection = Projection.Compile();

    public static AccountResponse ToResponse(this Account account) => CompiledProjection(account);
}
