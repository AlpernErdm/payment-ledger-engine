using System.Globalization;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;
using static PaymentLedger.UnitTests.Domain.DomainTestData;

namespace PaymentLedger.UnitTests.Domain;

public sealed class TransactionTests
{
    [Fact]
    public void Deposit_ToActiveAccount_CompletesAndCreditsBalance()
    {
        var account = ActiveAccount(balance: 10m);

        var transaction = Transaction.Deposit(account, 25.50m, Metadata(), Now);

        transaction.Status.ShouldBe(TransactionStatus.Completed);
        transaction.Type.ShouldBe(TransactionType.Deposit);
        transaction.ProcessedAt.ShouldBe(Now);
        account.Balance.ShouldBe(35.50m);

        var entry = transaction.LedgerEntries.ShouldHaveSingleItem();
        entry.AccountId.ShouldBe(account.Id);
        entry.Direction.ShouldBe(EntryDirection.Credit);
        entry.Amount.ShouldBe(25.50m);
        entry.BalanceAfter.ShouldBe(35.50m);
    }

    [Fact]
    public void Deposit_ToInactiveAccount_FailsWithoutTouchingBalance()
    {
        var account = InactiveAccount(balance: 10m);

        var transaction = Transaction.Deposit(account, 5m, Metadata(), Now);

        transaction.Status.ShouldBe(TransactionStatus.Failed);
        transaction.FailureCode.ShouldBe(AccountErrors.InactiveCode);
        transaction.FailureReason.ShouldNotBeNullOrWhiteSpace();
        transaction.LedgerEntries.ShouldBeEmpty();
        account.Balance.ShouldBe(10m);
    }

    [Fact]
    public void Withdraw_WithSufficientFunds_CompletesAndDebitsBalance()
    {
        var account = ActiveAccount(balance: 100m);

        var transaction = Transaction.Withdraw(account, 40m, Metadata(), Now);

        transaction.Status.ShouldBe(TransactionStatus.Completed);
        account.Balance.ShouldBe(60m);
        var entry = transaction.LedgerEntries.ShouldHaveSingleItem();
        entry.Direction.ShouldBe(EntryDirection.Debit);
        entry.BalanceAfter.ShouldBe(60m);
    }

    [Fact]
    public void Withdraw_WithInsufficientFunds_FailsAndKeepsBalance()
    {
        var account = ActiveAccount(balance: 30m);

        var transaction = Transaction.Withdraw(account, 30.01m, Metadata(), Now);

        transaction.Status.ShouldBe(TransactionStatus.Failed);
        transaction.FailureCode.ShouldBe(AccountErrors.InsufficientFundsCode);
        transaction.LedgerEntries.ShouldBeEmpty();
        account.Balance.ShouldBe(30m);
    }

    [Fact]
    public void Transfer_MovesMoneyAndProducesBalancedEntries()
    {
        var source = ActiveAccount(balance: 500m);
        var destination = ActiveAccount(balance: 20m);

        var transaction = Transaction.Transfer(source, destination, 125.75m, Metadata(), Now);

        transaction.Status.ShouldBe(TransactionStatus.Completed);
        source.Balance.ShouldBe(374.25m);
        destination.Balance.ShouldBe(145.75m);
        transaction.LedgerEntries.Count.ShouldBe(2);

        var debits = transaction.LedgerEntries.Where(e => e.Direction == EntryDirection.Debit).Sum(e => e.Amount);
        var credits = transaction.LedgerEntries.Where(e => e.Direction == EntryDirection.Credit).Sum(e => e.Amount);
        debits.ShouldBe(credits);
    }

    [Fact]
    public void Transfer_ToInactiveDestination_FailsAndLeavesSourceUntouched()
    {
        var source = ActiveAccount(balance: 500m);
        var destination = InactiveAccount();

        var transaction = Transaction.Transfer(source, destination, 100m, Metadata(), Now);

        transaction.Status.ShouldBe(TransactionStatus.Failed);
        transaction.FailureCode.ShouldBe(AccountErrors.InactiveCode);
        source.Balance.ShouldBe(500m);
        destination.Balance.ShouldBe(0m);
        transaction.LedgerEntries.ShouldBeEmpty();
    }

    [Fact]
    public void Transfer_BetweenDifferentCurrencies_FailsWithCurrencyMismatch()
    {
        var source = ActiveAccount(balance: 500m, currency: Currency.TRY);
        var destination = ActiveAccount(currency: Currency.USD);

        var transaction = Transaction.Transfer(source, destination, 100m, Metadata(), Now);

        transaction.Status.ShouldBe(TransactionStatus.Failed);
        transaction.FailureCode.ShouldBe(AccountErrors.CurrencyMismatchCode);
        source.Balance.ShouldBe(500m);
    }

    [Fact]
    public void Transfer_ToSameAccount_Throws()
    {
        var account = ActiveAccount(balance: 100m);

        Should.Throw<ArgumentException>(() => Transaction.Transfer(account, account, 10m, Metadata(), Now));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("0.001")]
    [InlineData("1000000000.01")]
    public void Create_WithInvalidAmount_Throws(string amount)
    {
        var account = ActiveAccount(balance: 100m);

        Should.Throw<ArgumentOutOfRangeException>(
            () => Transaction.Deposit(account, decimal.Parse(amount, CultureInfo.InvariantCulture), Metadata(), Now));
    }

    [Fact]
    public void Create_KeepsMetadataAndAssignsTimeOrderedId()
    {
        var account = ActiveAccount();
        var metadata = new TransactionMetadata("TX-REF-1", "salary", "key-1");

        var transaction = Transaction.Deposit(account, 1m, metadata, Now);

        transaction.ReferenceNumber.ShouldBe("TX-REF-1");
        transaction.Description.ShouldBe("salary");
        transaction.IdempotencyKey.ShouldBe("key-1");
        transaction.Currency.ShouldBe(account.Currency);
        transaction.Id.Version.ShouldBe(7);
    }
}
