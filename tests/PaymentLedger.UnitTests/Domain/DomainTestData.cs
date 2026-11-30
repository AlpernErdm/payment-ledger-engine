using System.Globalization;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.UnitTests.Domain;

internal static class DomainTestData
{
    public static readonly DateTimeOffset Now = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    public static TransactionMetadata Metadata(string? idempotencyKey = null) =>
        new($"TX-TEST-{Guid.NewGuid():N}", "unit test", idempotencyKey);

    public static Account ActiveAccount(decimal balance = 0m, Currency currency = Currency.TRY)
    {
        var account = Account.Open(Guid.NewGuid(), Random.Shared.NextInt64(1_000_000_000_000_000, 10_000_000_000_000_000).ToString(CultureInfo.InvariantCulture), currency, Now);

        if (balance > 0)
        {
            Transaction.Deposit(account, balance, Metadata(), Now);
        }

        return account;
    }

    public static Account InactiveAccount(decimal balance = 0m, Currency currency = Currency.TRY)
    {
        var account = ActiveAccount(balance, currency);
        account.ChangeStatus(AccountStatus.Inactive, Now);
        return account;
    }
}
