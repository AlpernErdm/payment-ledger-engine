using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PaymentLedger.Application.Accounts;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Customers;
using PaymentLedger.Application.Transactions;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.IntegrationTests.Infrastructure;

namespace PaymentLedger.IntegrationTests;

[Collection(LedgerApiCollection.Name)]
public sealed class CustomerSelfServiceTests(LedgerApiFactory factory)
{
    private const string Password = "Str0ngPassw0rd";

    [Fact]
    public async Task Customer_ActivatesDigitalBankingAndSignsIn()
    {
        var (customer, _, client) = await CreateSignedInCustomerAsync();

        var profile = await client.GetAsync<CustomerResponse>($"/api/v1/customers/{customer.Id}");

        profile.Id.ShouldBe(customer.Id);
    }

    [Fact]
    public async Task NewCustomer_RegistersAndIsSignedInWithATryAccount()
    {
        var anonymous = factory.CreateClient();
        var email = TestData.UniqueEmail();
        var nationalId = TestData.NationalId();
        var request = new
        {
            firstName = TestData.UniqueName(),
            lastName = TestData.UniqueName(),
            email,
            phoneNumber = "+905321112233",
            nationalId,
            password = Password,
        };

        var registration = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/register", request);
        var duplicate = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/register", request with { email = TestData.UniqueEmail() });
        var signIn = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/token", new { email, password = Password });

        await registration.ShouldHaveStatusAsync(HttpStatusCode.Created);
        (await duplicate.ReadProblemAsync(HttpStatusCode.Conflict)).Code().ShouldBe("CUSTOMER_NATIONAL_ID_EXISTS");
        await signIn.ShouldHaveStatusAsync(HttpStatusCode.OK);

        var token = (await registration.Content.ReadFromJsonAsync<TokenPayload>())!.AccessToken;
        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var client = new LedgerClient(http);
        var customerId = new Microsoft.IdentityModel.JsonWebTokens.JsonWebToken(token).GetClaim("customer_id").Value;

        var accounts = await client.GetAsync<List<AccountResponse>>($"/api/v1/customers/{customerId}/accounts");
        var account = accounts.ShouldHaveSingleItem();
        account.Currency.ShouldBe(Currency.TRY);
        account.Balance.ShouldBe(0m);
        await (await client.DepositAsync(account.Id, 100m)).ShouldHaveStatusAsync(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Activation_IsRejectedForMismatchedIdentityDuplicatesAndWeakPasswords()
    {
        var operatorClient = await factory.CreateLedgerClientAsync();
        var anonymous = factory.CreateClient();
        var registration = NewRegistration();
        await operatorClient.CreateCustomerAsync(registration.Customer);

        var wrongEmail = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/activate", new { registration.NationalId, email = "someone@example.com", password = Password });
        var weak = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/activate", new { registration.NationalId, registration.Email, password = "weak" });
        var first = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/activate", new { registration.NationalId, registration.Email, password = Password });
        var second = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/activate", new { registration.NationalId, registration.Email, password = Password });

        (await wrongEmail.ReadProblemAsync(HttpStatusCode.UnprocessableEntity)).Code().ShouldBe("DIGITAL_BANKING_ACTIVATION_REJECTED");
        (await weak.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("password", out _).ShouldBeTrue();
        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await second.ReadProblemAsync(HttpStatusCode.Conflict)).Code().ShouldBe("DIGITAL_BANKING_ALREADY_ACTIVE");
    }

    [Fact]
    public async Task RepeatedWrongPasswords_LockSigningIn()
    {
        var (_, email, _) = await CreateSignedInCustomerAsync();
        var anonymous = factory.CreateClient();

        HttpResponseMessage last = new();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            last = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/token", new { email, password = "Wrong-passw0rd" });
        }

        (await last.ReadProblemAsync(HttpStatusCode.Unauthorized)).Code().ShouldBe("SIGN_IN_LOCKED");
        var correct = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/token", new { email, password = Password });
        (await correct.ReadProblemAsync(HttpStatusCode.Unauthorized)).Code().ShouldBe("SIGN_IN_LOCKED");
    }

    [Fact]
    public async Task Customer_SeesOnlyOwnRecords()
    {
        var operatorClient = await factory.CreateLedgerClientAsync();
        var (customer, _, client) = await CreateSignedInCustomerAsync();
        var own = await operatorClient.OpenAccountAsync(customer.Id);
        var foreign = await operatorClient.CreateAccountAsync(initialBalance: 50m);

        await (await client.Http.GetAsync(new Uri($"/api/v1/accounts/{own.Id}", UriKind.Relative))).ShouldHaveStatusAsync(HttpStatusCode.OK);
        (await client.GetAsync<List<AccountResponse>>($"/api/v1/customers/{customer.Id}/accounts")).ShouldHaveSingleItem().Id.ShouldBe(own.Id);

        await ExpectNotFoundAsync(client, $"/api/v1/accounts/{foreign.Id}");
        await ExpectNotFoundAsync(client, $"/api/v1/customers/{foreign.CustomerId}");
        await ExpectNotFoundAsync(client, $"/api/v1/customers/{foreign.CustomerId}/accounts");
        await ExpectNotFoundAsync(client, $"/api/v1/accounts/{foreign.Id}/transactions");
        await ExpectNotFoundAsync(client, $"/api/v1/reports/accounts/{foreign.Id}/statement");

        (await client.Http.GetAsync(new Uri("/api/v1/customers", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.Http.GetAsync(new Uri("/api/v1/reports/statistics", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await (await client.Http.GetAsync(new Uri($"/api/v1/reports/accounts/{own.Id}/statement", UriKind.Relative))).ShouldHaveStatusAsync(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Customer_MovesMoneyOnlyFromOwnAccounts()
    {
        var operatorClient = await factory.CreateLedgerClientAsync();
        var (customer, _, client) = await CreateSignedInCustomerAsync();
        var own = await operatorClient.OpenAccountAsync(customer.Id);
        var foreign = await operatorClient.CreateAccountAsync(initialBalance: 200m);

        await (await client.DepositAsync(own.Id, 500m)).ShouldHaveStatusAsync(HttpStatusCode.Created);
        await (await client.WithdrawAsync(own.Id, 100m)).ShouldHaveStatusAsync(HttpStatusCode.Created);
        (await (await client.WithdrawAsync(foreign.Id, 10m)).ReadProblemAsync(HttpStatusCode.NotFound)).Code().ShouldBe("ACCOUNT_NOT_FOUND");
        (await (await client.TransferAsync(foreign.Id, own.Id, 10m)).ReadProblemAsync(HttpStatusCode.NotFound)).Code().ShouldBe("ACCOUNT_NOT_FOUND");

        (await client.GetAccountAsync(own.Id)).Balance.ShouldBe(400m);
        (await operatorClient.GetAccountAsync(foreign.Id)).Balance.ShouldBe(200m);
    }

    [Fact]
    public async Task Customer_TransfersToAnotherCustomerByAccountNumber_AndRecipientSeesOnlyOwnEntry()
    {
        var operatorClient = await factory.CreateLedgerClientAsync();
        var (sender, _, senderClient) = await CreateSignedInCustomerAsync();
        var (recipient, _, recipientClient) = await CreateSignedInCustomerAsync();
        var source = await operatorClient.OpenAccountAsync(sender.Id);
        var destination = await operatorClient.OpenAccountAsync(recipient.Id);
        await senderClient.DepositAsync(source.Id, 1_000m);

        var holder = await senderClient.GetAsync<RecipientResponse>($"/api/v1/accounts/recipient?accountNumber={destination.AccountNumber}");
        var response = await senderClient.Http.PostAsJsonAsync(
            "/api/v1/transactions/transfers",
            new { sourceAccountId = source.Id, destinationAccountNumber = destination.AccountNumber, amount = 250m },
            LedgerClient.Json);

        holder.MaskedHolderName.ShouldBe($"{recipient.FirstName[..2]}{new string('*', recipient.FirstName.Length - 2)} {recipient.LastName[..2]}{new string('*', recipient.LastName.Length - 2)}");
        holder.Currency.ShouldBe(Currency.TRY);
        await response.ShouldHaveStatusAsync(HttpStatusCode.Created);
        var transfer = await LedgerClient.ReadTransactionAsync(response);

        var seenByRecipient = await recipientClient.GetAsync<TransactionResponse>($"/api/v1/transactions/{transfer.Id}");
        seenByRecipient.LedgerEntries.ShouldHaveSingleItem().AccountId.ShouldBe(destination.Id);
        (await recipientClient.GetAccountAsync(destination.Id)).Balance.ShouldBe(250m);

        var history = await recipientClient.GetAsync<PagedResult<TransactionHistoryItem>>($"/api/v1/accounts/{destination.Id}/transactions");
        history.Items.ShouldHaveSingleItem().Id.ShouldBe(transfer.Id);
    }

    [Fact]
    public async Task Customer_CanOpenOwnAccountsButCannotManageOthers()
    {
        var operatorClient = await factory.CreateLedgerClientAsync();
        var (customer, _, client) = await CreateSignedInCustomerAsync();
        var other = await operatorClient.CreateCustomerAsync();

        var ownAccount = await client.Http.PostAsJsonAsync($"/api/v1/customers/{customer.Id}/accounts", new { currency = "EUR" });
        var foreignAccount = await client.Http.PostAsJsonAsync($"/api/v1/customers/{other.Id}/accounts", new { currency = "EUR" });

        await ownAccount.ShouldHaveStatusAsync(HttpStatusCode.Created);
        (await foreignAccount.ReadProblemAsync(HttpStatusCode.NotFound)).Code().ShouldBe("CUSTOMER_NOT_FOUND");

        var opened = (await ownAccount.Content.ReadFromJsonAsync<AccountResponse>(LedgerClient.Json))!;
        var statusChange = await client.Http.PutAsJsonAsync($"/api/v1/accounts/{opened.Id}/status", new { status = "Inactive" });
        statusChange.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static async Task ExpectNotFoundAsync(LedgerClient client, string url)
    {
        var response = await client.Http.GetAsync(new Uri(url, UriKind.Relative));
        await response.ShouldHaveStatusAsync(HttpStatusCode.NotFound);
    }

    private async Task<(CustomerResponse Customer, string Email, LedgerClient Client)> CreateSignedInCustomerAsync()
    {
        var operatorClient = await factory.CreateLedgerClientAsync();
        var registration = NewRegistration();
        var customer = await operatorClient.CreateCustomerAsync(registration.Customer);
        var anonymous = factory.CreateClient();

        var activation = await anonymous.PostAsJsonAsync(
            "/api/v1/auth/customers/activate",
            new { registration.NationalId, registration.Email, password = Password });
        await activation.ShouldHaveStatusAsync(HttpStatusCode.NoContent);

        var signIn = await anonymous.PostAsJsonAsync("/api/v1/auth/customers/token", new { registration.Email, password = Password });
        await signIn.ShouldHaveStatusAsync(HttpStatusCode.OK);
        var token = (await signIn.Content.ReadFromJsonAsync<TokenPayload>())!.AccessToken;

        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (customer, registration.Email, new LedgerClient(http));
    }

    private static Registration NewRegistration()
    {
        var email = TestData.UniqueEmail();
        var nationalId = TestData.NationalId();
        return new Registration(
            email,
            nationalId,
            new
            {
                firstName = TestData.UniqueName(),
                lastName = TestData.UniqueName(),
                email,
                phoneNumber = "+905321112233",
                nationalId,
            });
    }

    private sealed record Registration(string Email, string NationalId, object Customer);

    private sealed record TokenPayload(string AccessToken);
}
