using System.Net;
using System.Net.Http.Json;
using PaymentLedger.Application.Customers;
using PaymentLedger.Application.Transactions;
using PaymentLedger.IntegrationTests.Infrastructure;

namespace PaymentLedger.IntegrationTests;

[Collection(LedgerApiCollection.Name)]
public sealed class ConcurrencyTests(LedgerApiFactory factory)
{
    [Fact]
    public async Task ParallelWithdrawals_NeverOverdrawTheAccount()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 100m);

        var responses = await Task.WhenAll(Enumerable.Range(0, 40).Select(_ => client.WithdrawAsync(account.Id, 5m)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(20);
        responses.Count(response => response.StatusCode == HttpStatusCode.UnprocessableEntity).ShouldBe(20);
        (await client.GetAccountAsync(account.Id)).Balance.ShouldBe(0m);

        var balancesAfter = new List<decimal>();
        foreach (var response in responses.Where(response => response.StatusCode == HttpStatusCode.Created))
        {
            balancesAfter.Add((await LedgerClient.ReadTransactionAsync(response)).LedgerEntries.Single().BalanceAfter);
        }

        balancesAfter.Order().ShouldBe(Enumerable.Range(0, 20).Select(step => step * 5m));
    }

    [Fact]
    public async Task OpposingTransfers_DoNotDeadlockAndConserveMoney()
    {
        var client = await factory.CreateLedgerClientAsync();
        var first = await client.CreateAccountAsync(initialBalance: 1_000m);
        var second = await client.CreateAccountAsync(initialBalance: 1_000m);

        var transfers = Enumerable.Range(0, 60).Select(index => index % 2 == 0
            ? client.TransferAsync(first.Id, second.Id, 10m)
            : client.TransferAsync(second.Id, first.Id, 10m));
        var responses = await Task.WhenAll(transfers);

        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.Created);
        (await client.GetAccountAsync(first.Id)).Balance.ShouldBe(1_000m);
        (await client.GetAccountAsync(second.Id)).Balance.ShouldBe(1_000m);
    }

    [Fact]
    public async Task ConcurrentRequestsWithSameIdempotencyKey_MoveMoneyExactlyOnce()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync();
        var key = $"concurrent-{Guid.NewGuid():N}";

        var responses = await Task.WhenAll(Enumerable.Range(0, 15).Select(_ => client.DepositAsync(account.Id, 25m, key)));

        responses.ShouldAllBe(response => response.IsSuccessStatusCode);
        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        var transactionIds = new HashSet<Guid>();
        foreach (var response in responses)
        {
            transactionIds.Add((await LedgerClient.ReadTransactionAsync(response)).Id);
        }

        transactionIds.Count.ShouldBe(1);
        (await client.GetAccountAsync(account.Id)).Balance.ShouldBe(25m);
    }

    [Fact]
    public async Task ConcurrentCustomerUpdatesWithSameVersion_OnlyOneWins()
    {
        var client = await factory.CreateLedgerClientAsync();
        var customer = await client.CreateCustomerAsync();

        var updates = Enumerable.Range(0, 5).Select(index =>
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/customers/{customer.Id}")
            {
                Content = JsonContent.Create(new
                {
                    firstName = $"Name{(char)('a' + index)}",
                    lastName = customer.LastName,
                    email = customer.Email,
                    phoneNumber = customer.PhoneNumber,
                }),
            };
            request.Headers.TryAddWithoutValidation("If-Match", $"\"{customer.Version}\"");
            return client.Http.SendAsync(request);
        });
        var responses = await Task.WhenAll(updates);

        responses.Count(response => response.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        responses.Where(response => response.StatusCode != HttpStatusCode.OK)
            .ShouldAllBe(response => response.StatusCode == HttpStatusCode.PreconditionFailed
                || response.StatusCode == HttpStatusCode.Conflict);

        var winner = await responses.Single(response => response.StatusCode == HttpStatusCode.OK)
            .Content.ReadFromJsonAsync<CustomerResponse>(LedgerClient.Json);
        (await client.GetAsync<CustomerResponse>($"/api/v1/customers/{customer.Id}")).FirstName.ShouldBe(winner!.FirstName);
    }

    [Fact]
    public async Task ConcurrentLedgerActivity_KeepsBalanceEqualToSumOfEntries()
    {
        var client = await factory.CreateLedgerClientAsync();
        var hub = await client.CreateAccountAsync(initialBalance: 500m);
        var spokes = new[]
        {
            await client.CreateAccountAsync(initialBalance: 100m),
            await client.CreateAccountAsync(initialBalance: 100m),
            await client.CreateAccountAsync(initialBalance: 100m),
        };

        var operations = Enumerable.Range(0, 45).Select(index => (index % 3) switch
        {
            0 => client.TransferAsync(hub.Id, spokes[index / 3 % spokes.Length].Id, 7m),
            1 => client.TransferAsync(spokes[index / 3 % spokes.Length].Id, hub.Id, 3m),
            _ => client.WithdrawAsync(hub.Id, 11m),
        });
        await Task.WhenAll(operations);

        decimal total = 0;
        foreach (var account in spokes.Append(hub))
        {
            var current = await client.GetAccountAsync(account.Id);
            var statement = await (await factory.CreateLedgerClientAsync(LedgerApiFactory.AuditorRole))
                .GetAsync<PaymentLedger.Application.Reports.AccountStatementReport>(
                    $"/api/v1/reports/accounts/{account.Id}/statement?pageSize=1");
            statement.ClosingBalance.ShouldBe(current.Balance);
            total += current.Balance;
        }

        var withdrawn = (await client.GetAsync<PaymentLedger.Application.Common.PagedResult<TransactionHistoryItem>>(
                $"/api/v1/accounts/{hub.Id}/transactions?type=Withdrawal&status=Completed&pageSize=100"))
            .Items.Sum(item => item.Amount);
        (total + withdrawn).ShouldBe(800m);
    }
}
