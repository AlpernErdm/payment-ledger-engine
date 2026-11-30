using PaymentLedger.Domain.Accounts;
using static PaymentLedger.UnitTests.Domain.DomainTestData;

namespace PaymentLedger.UnitTests.Domain;

public sealed class AccountTests
{
    [Fact]
    public void Open_CreatesActiveAccountWithZeroBalance()
    {
        var customerId = Guid.NewGuid();

        var account = Account.Open(customerId, "4000123412341234", Currency.USD, Now);

        account.Id.ShouldNotBe(Guid.Empty);
        account.CustomerId.ShouldBe(customerId);
        account.Balance.ShouldBe(0m);
        account.Currency.ShouldBe(Currency.USD);
        account.Status.ShouldBe(AccountStatus.Active);
        account.CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public void Open_WithoutCustomer_Throws()
    {
        Should.Throw<ArgumentException>(() => Account.Open(Guid.Empty, "4000123412341234", Currency.TRY, Now));
    }

    [Fact]
    public void Open_WithUnsupportedCurrency_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Account.Open(Guid.NewGuid(), "4000123412341234", (Currency)99, Now));
    }

    [Fact]
    public void ChangeStatus_ToInactive_UpdatesStatusAndTimestamp()
    {
        var account = ActiveAccount();
        var later = Now.AddMinutes(5);

        account.ChangeStatus(AccountStatus.Inactive, later);

        account.Status.ShouldBe(AccountStatus.Inactive);
        account.UpdatedAt.ShouldBe(later);
    }

    [Fact]
    public void ChangeStatus_ToCurrentStatus_IsNoOp()
    {
        var account = ActiveAccount();

        account.ChangeStatus(AccountStatus.Active, Now.AddHours(1));

        account.UpdatedAt.ShouldBe(Now);
    }

    [Fact]
    public void CanDebit_WhenAccountIsInactive_ReturnsInactiveError()
    {
        var account = InactiveAccount(balance: 100m);

        var result = account.CanDebit(10m, Currency.TRY);

        result.Error.Code.ShouldBe(AccountErrors.InactiveCode);
    }

    [Fact]
    public void CanDebit_WhenBalanceIsInsufficient_ReturnsInsufficientFunds()
    {
        var account = ActiveAccount(balance: 50m);

        var result = account.CanDebit(50.01m, Currency.TRY);

        result.Error.Code.ShouldBe(AccountErrors.InsufficientFundsCode);
    }

    [Fact]
    public void CanDebit_WithExactBalance_Succeeds()
    {
        var account = ActiveAccount(balance: 50m);

        account.CanDebit(50m, Currency.TRY).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void CanCredit_WithDifferentCurrency_ReturnsCurrencyMismatch()
    {
        var account = ActiveAccount(currency: Currency.EUR);

        var result = account.CanCredit(Currency.TRY);

        result.Error.Code.ShouldBe(AccountErrors.CurrencyMismatchCode);
    }
}
