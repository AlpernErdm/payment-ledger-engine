using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PaymentLedger.Application.Accounts;
using PaymentLedger.Application.Customers;
using PaymentLedger.Application.Transactions;
using PaymentLedger.Domain.Accounts;

namespace PaymentLedger.IntegrationTests.Infrastructure;

public sealed class LedgerClient(HttpClient http)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public HttpClient Http => http;

    public async Task<CustomerResponse> CreateCustomerAsync(object? request = null)
    {
        var response = await http.PostAsJsonAsync("/api/v1/customers", request ?? TestData.NewCustomer(), Json);
        await response.ShouldHaveStatusAsync(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<CustomerResponse>(Json))!;
    }

    public async Task<AccountResponse> OpenAccountAsync(Guid customerId, Currency currency = Currency.TRY)
    {
        var response = await http.PostAsJsonAsync($"/api/v1/customers/{customerId}/accounts", new { currency }, Json);
        await response.ShouldHaveStatusAsync(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<AccountResponse>(Json))!;
    }

    public async Task<AccountResponse> CreateAccountAsync(decimal initialBalance = 0m, Currency currency = Currency.TRY)
    {
        var customer = await CreateCustomerAsync();
        var account = await OpenAccountAsync(customer.Id, currency);

        if (initialBalance > 0)
        {
            var deposit = await DepositAsync(account.Id, initialBalance);
            await deposit.ShouldHaveStatusAsync(HttpStatusCode.Created);
        }

        return await GetAccountAsync(account.Id);
    }

    public Task<HttpResponseMessage> DepositAsync(
        Guid accountId,
        decimal amount,
        string? idempotencyKey = null,
        string? description = null) =>
        PostMoneyMovementAsync("deposits", new { accountId, amount, description }, idempotencyKey);

    public Task<HttpResponseMessage> WithdrawAsync(Guid accountId, decimal amount, string? idempotencyKey = null) =>
        PostMoneyMovementAsync("withdrawals", new { accountId, amount }, idempotencyKey);

    public Task<HttpResponseMessage> TransferAsync(
        Guid sourceAccountId,
        Guid destinationAccountId,
        decimal amount,
        string? idempotencyKey = null) =>
        PostMoneyMovementAsync(
            "transfers",
            new { sourceAccountId, destinationAccountId, amount },
            idempotencyKey);

    public Task<AccountResponse> GetAccountAsync(Guid accountId) => GetAsync<AccountResponse>($"/api/v1/accounts/{accountId}");

    public async Task<T> GetAsync<T>(string url)
    {
        var response = await http.GetAsync(new Uri(url, UriKind.Relative));
        await response.ShouldHaveStatusAsync(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public static async Task<TransactionResponse> ReadTransactionAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<TransactionResponse>(Json))!;

    private Task<HttpResponseMessage> PostMoneyMovementAsync(string resource, object body, string? idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/transactions/{resource}")
        {
            Content = JsonContent.Create(body, options: Json),
        };

        if (idempotencyKey is not null)
        {
            request.Headers.Add(IdempotencyKey.HeaderName, idempotencyKey);
        }

        return http.SendAsync(request);
    }
}
