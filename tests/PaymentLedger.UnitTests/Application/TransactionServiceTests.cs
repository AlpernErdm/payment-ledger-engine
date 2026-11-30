using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Application.Transactions;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Transactions;
using PaymentLedger.UnitTests.Application.Fakes;
using PaymentLedger.UnitTests.Domain;

namespace PaymentLedger.UnitTests.Application;

public sealed class TransactionServiceTests
{
    private readonly InMemoryLedger _ledger = new();
    private readonly FakeCurrentUser _currentUser = FakeCurrentUser.Staff();
    private readonly TransactionService _service;

    public TransactionServiceTests()
    {
        _service = new TransactionService(
            _ledger,
            _ledger,
            _ledger,
            _ledger,
            new DepositRequestValidator(),
            new WithdrawalRequestValidator(),
            new TransferRequestValidator(),
            new AccessGuard(_currentUser, _ledger),
            new FakeTimeProvider(DomainTestData.Now),
            NullLogger<TransactionService>.Instance);
    }

    [Fact]
    public async Task Deposit_ToExistingAccount_CompletesAndPersists()
    {
        var account = _ledger.AddAccount();

        var result = await _service.DepositAsync(new DepositRequest(account.Id, 150m, "  salary  "), null, default);

        var transaction = result.Value.Transaction;
        transaction.Status.ShouldBe(TransactionStatus.Completed);
        transaction.Description.ShouldBe("salary");
        transaction.ReferenceNumber.ShouldStartWith("TX-UNIT-");
        result.Value.IsReplay.ShouldBeFalse();
        account.Balance.ShouldBe(150m);
        _ledger.Committed.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Deposit_ToUnknownAccount_ReturnsNotFoundAndPersistsNothing()
    {
        var unknownAccountId = Guid.NewGuid();

        var result = await _service.DepositAsync(new DepositRequest(unknownAccountId, 10m, null), null, default);

        result.Error.Type.ShouldBe(ErrorType.NotFound);
        result.Error.Code.ShouldBe("ACCOUNT_NOT_FOUND");
        _ledger.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Withdraw_WithInsufficientFunds_PersistsFailedTransactionForAudit()
    {
        var account = _ledger.AddAccount(balance: 20m);

        var result = await _service.WithdrawAsync(new WithdrawalRequest(account.Id, 20.01m, null), null, default);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Transaction.Status.ShouldBe(TransactionStatus.Failed);
        result.Value.Transaction.FailureCode.ShouldBe(AccountErrors.InsufficientFundsCode);
        account.Balance.ShouldBe(20m);
        _ledger.Committed.ShouldHaveSingleItem().Status.ShouldBe(TransactionStatus.Failed);
    }

    [Fact]
    public async Task Transfer_LocksBothAccountsInOneRequestAndMovesMoney()
    {
        var source = _ledger.AddAccount(balance: 100m);
        var destination = _ledger.AddAccount();

        var result = await _service.TransferAsync(new TransferRequest(source.Id, destination.Id, 60m, null), null, default);

        result.Value.Transaction.Status.ShouldBe(TransactionStatus.Completed);
        result.Value.Transaction.LedgerEntries.Count.ShouldBe(2);
        source.Balance.ShouldBe(40m);
        destination.Balance.ShouldBe(60m);
        _ledger.LockedAccountSets.ShouldHaveSingleItem().ShouldBe([source.Id, destination.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task InvalidRequest_ReturnsValidationErrorWithoutTouchingAccounts()
    {
        var account = _ledger.AddAccount();

        var result = await _service.TransferAsync(new TransferRequest(account.Id, account.Id, 0m, null), null, default);

        var validation = result.Error.ShouldBeOfType<ValidationError>();
        validation.Failures.Keys.ShouldBe(["destinationAccountId", "amount"], ignoreOrder: true);
        _ledger.LockedAccountSets.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("ünicode")]
    public async Task InvalidIdempotencyKey_ReturnsValidationError(string idempotencyKey)
    {
        var account = _ledger.AddAccount();

        var result = await _service.DepositAsync(new DepositRequest(account.Id, 10m, null), idempotencyKey, default);

        result.Error.ShouldBeOfType<ValidationError>().Failures.ShouldContainKey(IdempotencyKey.HeaderName);
    }

    [Fact]
    public async Task RepeatedRequestWithSameIdempotencyKey_ReplaysOriginalWithoutMovingMoneyAgain()
    {
        var account = _ledger.AddAccount();
        var request = new DepositRequest(account.Id, 75m, null);

        var first = await _service.DepositAsync(request, "deposit-1", default);
        var second = await _service.DepositAsync(request, "deposit-1", default);

        second.Value.IsReplay.ShouldBeTrue();
        second.Value.Transaction.Id.ShouldBe(first.Value.Transaction.Id);
        account.Balance.ShouldBe(75m);
        _ledger.Committed.Count.ShouldBe(1);
    }

    [Fact]
    public async Task SameIdempotencyKeyWithDifferentPayload_IsRejected()
    {
        var account = _ledger.AddAccount();
        await _service.DepositAsync(new DepositRequest(account.Id, 75m, null), "deposit-2", default);

        var result = await _service.DepositAsync(new DepositRequest(account.Id, 80m, null), "deposit-2", default);

        result.Error.Code.ShouldBe(TransactionErrors.IdempotencyKeyReusedCode);
        account.Balance.ShouldBe(75m);
    }

    [Fact]
    public async Task ConcurrentDuplicateDetectedByUniqueConstraint_ReturnsTheWinningTransaction()
    {
        var account = _ledger.AddAccount();
        var winner = Transaction.Deposit(account, 30m, new TransactionMetadata("TX-WINNER", null, "deposit-3"), DomainTestData.Now);
        _ledger.BeforeNextSave = () =>
        {
            _ledger.Commit(winner);
            throw new UniqueConstraintViolationException("ix_transactions_idempotency_key", new InvalidOperationException());
        };

        var result = await _service.DepositAsync(new DepositRequest(account.Id, 30m, null), "deposit-3", default);

        result.Value.IsReplay.ShouldBeTrue();
        result.Value.Transaction.ReferenceNumber.ShouldBe("TX-WINNER");
    }

    [Fact]
    public async Task UniqueViolationWithoutIdempotencyKey_IsNotSwallowed()
    {
        var account = _ledger.AddAccount();
        _ledger.BeforeNextSave = () =>
            throw new UniqueConstraintViolationException("ix_transactions_reference_number", new InvalidOperationException());

        await Should.ThrowAsync<UniqueConstraintViolationException>(
            () => _service.DepositAsync(new DepositRequest(account.Id, 30m, null), null, default));
    }

    [Fact]
    public async Task Customer_CannotMoveMoneyFromAnotherCustomersAccount()
    {
        var foreign = _ledger.AddAccount(balance: 500m);
        _currentUser.CustomerId = Guid.NewGuid();

        var result = await _service.WithdrawAsync(new WithdrawalRequest(foreign.Id, 10m, null), null, default);

        result.Error.Code.ShouldBe("ACCOUNT_NOT_FOUND");
        _ledger.LockedAccountSets.ShouldBeEmpty();
        foreign.Balance.ShouldBe(500m);
    }

    [Fact]
    public async Task Customer_CanTransferFromOwnAccountToAnotherCustomerByAccountNumber()
    {
        var own = _ledger.AddAccount(balance: 300m);
        var recipient = _ledger.AddAccount();
        _currentUser.CustomerId = own.CustomerId;

        var result = await _service.TransferAsync(
            new TransferRequest(own.Id, null, 120m, null, $" {recipient.AccountNumber[..8]} {recipient.AccountNumber[8..]} "),
            null,
            default);

        result.Value.Transaction.DestinationAccountId.ShouldBe(recipient.Id);
        own.Balance.ShouldBe(180m);
        recipient.Balance.ShouldBe(120m);
    }

    [Fact]
    public async Task Transfer_ToUnknownAccountNumber_ReturnsNotFound()
    {
        var source = _ledger.AddAccount(balance: 300m);

        var result = await _service.TransferAsync(new TransferRequest(source.Id, null, 10m, null, "4000000000000002"), null, default);

        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Transfer_ToSourceAccountNumber_IsRejected()
    {
        var source = _ledger.AddAccount(balance: 300m);

        var result = await _service.TransferAsync(new TransferRequest(source.Id, null, 10m, null, source.AccountNumber), null, default);

        result.Error.ShouldBeOfType<ValidationError>().Failures.ShouldContainKey("destinationAccountNumber");
    }

    [Fact]
    public async Task Transfer_WithBothOrNoDestination_IsRejected()
    {
        var source = _ledger.AddAccount(balance: 300m);
        var destination = _ledger.AddAccount();

        var both = await _service.TransferAsync(new TransferRequest(source.Id, destination.Id, 10m, null, destination.AccountNumber), null, default);
        var none = await _service.TransferAsync(new TransferRequest(source.Id, null, 10m, null), null, default);

        both.Error.ShouldBeOfType<ValidationError>().Failures.ShouldContainKey("destinationAccountId");
        none.Error.ShouldBeOfType<ValidationError>().Failures.ShouldContainKey("destinationAccountId");
    }
}