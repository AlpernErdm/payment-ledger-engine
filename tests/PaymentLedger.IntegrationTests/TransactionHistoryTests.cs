using System.Net;
using PaymentLedger.Application.Accounts;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Transactions;
using PaymentLedger.Domain.Transactions;
using PaymentLedger.IntegrationTests.Infrastructure;

namespace PaymentLedger.IntegrationTests;

[Collection(LedgerApiCollection.Name)]
public sealed class TransactionHistoryTests(LedgerApiFactory factory)
{
    [Fact]
    public async Task History_ReturnsDirectionAndCounterpartyRelativeToTheAccount()
    {
        var (client, account, counterparty) = await CreateAccountWithHistoryAsync();

        var history = await GetHistoryAsync(client, account, "pageSize=100");

        history.TotalCount.ShouldBe(5);
        var incoming = history.Items.Single(item => item.Type == TransactionType.Transfer && item.Direction == EntryDirection.Credit);
        incoming.CounterpartyAccountId.ShouldBe(counterparty.Id);
        var outgoing = history.Items.Single(item => item.Type == TransactionType.Transfer && item.Direction == EntryDirection.Debit);
        outgoing.CounterpartyAccountId.ShouldBe(counterparty.Id);
        history.Items.ShouldContain(item => item.Status == TransactionStatus.Failed && item.FailureCode == "INSUFFICIENT_FUNDS");
    }

    [Fact]
    public async Task History_FiltersByTypeStatusAndAmountRange()
    {
        var (client, account, _) = await CreateAccountWithHistoryAsync();

        var deposits = await GetHistoryAsync(client, account, "type=Deposit");
        var failed = await GetHistoryAsync(client, account, "status=Failed");
        var midRange = await GetHistoryAsync(client, account, "minAmount=50&maxAmount=200");

        deposits.Items.ShouldAllBe(item => item.Type == TransactionType.Deposit);
        deposits.TotalCount.ShouldBe(1);
        failed.Items.ShouldHaveSingleItem().Amount.ShouldBe(10_000m);
        midRange.Items.Select(item => item.Amount).ShouldBe([75m, 200m, 50m]);
    }

    [Fact]
    public async Task History_FiltersByDateRange()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 100m);
        await Task.Delay(50);
        var boundary = DateTimeOffset.UtcNow;
        await Task.Delay(50);
        await client.WithdrawAsync(account.Id, 10m);

        var before = await GetHistoryAsync(client, account, $"to={Uri.EscapeDataString(boundary.ToString("O"))}");
        var after = await GetHistoryAsync(client, account, $"from={Uri.EscapeDataString(boundary.ToString("O"))}");

        before.Items.ShouldHaveSingleItem().Type.ShouldBe(TransactionType.Deposit);
        after.Items.ShouldHaveSingleItem().Type.ShouldBe(TransactionType.Withdrawal);
    }

    [Fact]
    public async Task History_SortsAndPaginatesDeterministically()
    {
        var (client, account, _) = await CreateAccountWithHistoryAsync();

        var firstPage = await GetHistoryAsync(client, account, "sortBy=Amount&sortDirection=Asc&page=1&pageSize=2");
        var secondPage = await GetHistoryAsync(client, account, "sortBy=Amount&sortDirection=Asc&page=2&pageSize=2");
        var newestFirst = await GetHistoryAsync(client, account, "pageSize=100");

        firstPage.Items.Select(item => item.Amount).ShouldBe([50m, 75m]);
        secondPage.Items.Select(item => item.Amount).ShouldBe([200m, 1000m]);
        firstPage.TotalPages.ShouldBe(3);
        firstPage.HasNextPage.ShouldBeTrue();
        newestFirst.Items.Select(item => item.CreatedAt).ShouldBeInOrder(Shouldly.SortDirection.Descending);
    }

    [Fact]
    public async Task History_WithInvalidQuery_ReturnsValidationProblem()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync();

        var response = await client.Http.GetAsync(
            new Uri($"/api/v1/accounts/{account.Id}/transactions?minAmount=100&maxAmount=1&pageSize=1000", UriKind.Relative));

        var errors = (await response.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors");
        errors.TryGetProperty("maxAmount", out _).ShouldBeTrue();
        errors.TryGetProperty("pageSize", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task History_ForUnknownAccount_ReturnsNotFound()
    {
        var client = await factory.CreateLedgerClientAsync();

        var response = await client.Http.GetAsync(new Uri($"/api/v1/accounts/{Guid.NewGuid()}/transactions", UriKind.Relative));

        (await response.ReadProblemAsync(HttpStatusCode.NotFound)).Code().ShouldBe("ACCOUNT_NOT_FOUND");
    }

    private async Task<(LedgerClient Client, AccountResponse Account, AccountResponse Counterparty)> CreateAccountWithHistoryAsync()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 1000m);
        var counterparty = await client.CreateAccountAsync(initialBalance: 500m);

        await (await client.WithdrawAsync(account.Id, 50m)).ShouldHaveStatusAsync(HttpStatusCode.Created);
        await (await client.TransferAsync(account.Id, counterparty.Id, 200m)).ShouldHaveStatusAsync(HttpStatusCode.Created);
        await (await client.TransferAsync(counterparty.Id, account.Id, 75m)).ShouldHaveStatusAsync(HttpStatusCode.Created);
        await (await client.WithdrawAsync(account.Id, 10_000m)).ShouldHaveStatusAsync(HttpStatusCode.UnprocessableEntity);

        return (client, account, counterparty);
    }

    private static Task<PagedResult<TransactionHistoryItem>> GetHistoryAsync(
        LedgerClient client,
        AccountResponse account,
        string query) =>
        client.GetAsync<PagedResult<TransactionHistoryItem>>($"/api/v1/accounts/{account.Id}/transactions?{query}");
}
