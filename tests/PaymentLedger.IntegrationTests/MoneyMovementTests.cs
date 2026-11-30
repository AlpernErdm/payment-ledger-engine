using System.Net;
using PaymentLedger.Api.Controllers;
using PaymentLedger.Application.Transactions;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;
using PaymentLedger.IntegrationTests.Infrastructure;

namespace PaymentLedger.IntegrationTests;

[Collection(LedgerApiCollection.Name)]
public sealed class MoneyMovementTests(LedgerApiFactory factory)
{
    [Fact]
    public async Task Deposit_ReturnsCreatedTransactionWithLedgerEntryAndUpdatesBalance()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync();

        var response = await client.DepositAsync(account.Id, 1000.50m, description: "salary");

        await response.ShouldHaveStatusAsync(HttpStatusCode.Created);
        var transaction = await LedgerClient.ReadTransactionAsync(response);
        response.Headers.Location!.ToString().ShouldEndWith($"/api/v1/transactions/{transaction.Id}");
        transaction.Status.ShouldBe(TransactionStatus.Completed);
        transaction.ReferenceNumber.ShouldMatch("^TX[0-9]{8}[0-9A-Z]{10}$");
        transaction.LedgerEntries.ShouldHaveSingleItem().BalanceAfter.ShouldBe(1000.50m);
        (await client.GetAccountAsync(account.Id)).Balance.ShouldBe(1000.50m);
    }

    [Fact]
    public async Task MonetaryValues_AreSerializedWithTwoDecimals()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 250m);

        var json = await client.Http.GetStringAsync(new Uri($"/api/v1/accounts/{account.Id}", UriKind.Relative));

        json.ShouldContain("\"balance\":250.00");
    }

    [Fact]
    public async Task Transfer_MovesMoneyAtomicallyBetweenAccounts()
    {
        var client = await factory.CreateLedgerClientAsync();
        var source = await client.CreateAccountAsync(initialBalance: 500m);
        var destination = await client.CreateAccountAsync(initialBalance: 20m);

        var response = await client.TransferAsync(source.Id, destination.Id, 125.75m);

        await response.ShouldHaveStatusAsync(HttpStatusCode.Created);
        var transaction = await LedgerClient.ReadTransactionAsync(response);
        transaction.LedgerEntries.Count.ShouldBe(2);
        transaction.LedgerEntries.Single(entry => entry.Direction == EntryDirection.Debit).BalanceAfter.ShouldBe(374.25m);
        transaction.LedgerEntries.Single(entry => entry.Direction == EntryDirection.Credit).BalanceAfter.ShouldBe(145.75m);
        (await client.GetAccountAsync(source.Id)).Balance.ShouldBe(374.25m);
        (await client.GetAccountAsync(destination.Id)).Balance.ShouldBe(145.75m);
    }

    [Fact]
    public async Task Withdraw_WithInsufficientFunds_IsRecordedAsFailedAndLeavesBalanceUntouched()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 50m);

        var response = await client.WithdrawAsync(account.Id, 50.01m);

        var problem = await response.ReadProblemAsync(HttpStatusCode.UnprocessableEntity);
        problem.Code().ShouldBe("INSUFFICIENT_FUNDS");
        var failedId = problem.GetProperty("transaction").GetProperty("id").GetGuid();

        var stored = await client.GetAsync<TransactionResponse>($"/api/v1/transactions/{failedId}");
        stored.Status.ShouldBe(TransactionStatus.Failed);
        stored.FailureCode.ShouldBe("INSUFFICIENT_FUNDS");
        stored.LedgerEntries.ShouldBeEmpty();
        (await client.GetAccountAsync(account.Id)).Balance.ShouldBe(50m);
    }

    [Fact]
    public async Task Transfer_BetweenDifferentCurrencies_IsRejected()
    {
        var client = await factory.CreateLedgerClientAsync();
        var source = await client.CreateAccountAsync(initialBalance: 100m, Currency.TRY);
        var destination = await client.CreateAccountAsync(currency: Currency.EUR);

        var response = await client.TransferAsync(source.Id, destination.Id, 10m);

        (await response.ReadProblemAsync(HttpStatusCode.UnprocessableEntity)).Code().ShouldBe("CURRENCY_MISMATCH");
        (await client.GetAccountAsync(source.Id)).Balance.ShouldBe(100m);
    }

    [Theory]
    [InlineData("10.001")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1000000000.01")]
    public async Task MoneyMovement_WithInvalidAmount_ReturnsValidationProblem(string amount)
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync();

        var response = await client.Http.PostAsync(
            new Uri("/api/v1/transactions/deposits", UriKind.Relative),
            new StringContent($$"""{"accountId":"{{account.Id}}","amount":{{amount}}}""", System.Text.Encoding.UTF8, "application/json"));

        (await response.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("amount", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Transfer_ToUnknownAccount_ReturnsNotFoundWithoutSideEffects()
    {
        var client = await factory.CreateLedgerClientAsync();
        var source = await client.CreateAccountAsync(initialBalance: 100m);

        var response = await client.TransferAsync(source.Id, Guid.NewGuid(), 10m);

        (await response.ReadProblemAsync(HttpStatusCode.NotFound)).Code().ShouldBe("ACCOUNT_NOT_FOUND");
        (await client.GetAccountAsync(source.Id)).Balance.ShouldBe(100m);
    }

    [Fact]
    public async Task IdempotencyKey_ReplaysOriginalResultAndRejectsDifferentPayload()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync();
        var key = $"deposit-{Guid.NewGuid():N}";

        var first = await client.DepositAsync(account.Id, 42m, key);
        var replay = await client.DepositAsync(account.Id, 42m, key);
        var mismatch = await client.DepositAsync(account.Id, 43m, key);

        await first.ShouldHaveStatusAsync(HttpStatusCode.Created);
        await replay.ShouldHaveStatusAsync(HttpStatusCode.OK);
        replay.Headers.GetValues(TransactionsController.IdempotentReplayHeader).ShouldBe(["true"]);
        (await LedgerClient.ReadTransactionAsync(replay)).Id.ShouldBe((await LedgerClient.ReadTransactionAsync(first)).Id);
        (await mismatch.ReadProblemAsync(HttpStatusCode.UnprocessableEntity)).Code().ShouldBe("IDEMPOTENCY_KEY_REUSED");
        (await client.GetAccountAsync(account.Id)).Balance.ShouldBe(42m);
    }

    [Fact]
    public async Task Transaction_CanBeFetchedByIdAndReferenceNumber()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync();
        var created = await LedgerClient.ReadTransactionAsync(await client.DepositAsync(account.Id, 15m));

        var byId = await client.GetAsync<TransactionResponse>($"/api/v1/transactions/{created.Id}");
        var byReference = await client.GetAsync<TransactionResponse>($"/api/v1/transactions/by-reference/{created.ReferenceNumber}");

        byId.ShouldBeEquivalentTo(byReference);
        byId.LedgerEntries.ShouldHaveSingleItem().AccountId.ShouldBe(account.Id);

        var missing = await client.Http.GetAsync(new Uri($"/api/v1/transactions/{Guid.NewGuid()}", UriKind.Relative));
        (await missing.ReadProblemAsync(HttpStatusCode.NotFound)).Code().ShouldBe("TRANSACTION_NOT_FOUND");
    }

    [Fact]
    public async Task MalformedJson_ReturnsValidationProblem()
    {
        var client = await factory.CreateLedgerClientAsync();

        var response = await client.Http.PostAsync(
            new Uri("/api/v1/transactions/deposits", UriKind.Relative),
            new StringContent("{\"accountId\": ", System.Text.Encoding.UTF8, "application/json"));

        (await response.ReadProblemAsync(HttpStatusCode.BadRequest)).Code().ShouldBe("VALIDATION_FAILED");
    }
}
