using System.Net;
using System.Net.Http.Json;
using PaymentLedger.Application.Accounts;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Customers;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.IntegrationTests.Infrastructure;

namespace PaymentLedger.IntegrationTests;

[Collection(LedgerApiCollection.Name)]
public sealed class CustomersAndAccountsTests(LedgerApiFactory factory)
{
    [Fact]
    public async Task CreateCustomer_ReturnsLocationETagAndMaskedNationalId()
    {
        var client = await factory.CreateLedgerClientAsync();

        var localPart = Guid.NewGuid().ToString("N");
        var response = await client.Http.PostAsJsonAsync("/api/v1/customers", TestData.NewCustomer(email: $"  MiXeD.{localPart}@Example.com "));

        await response.ShouldHaveStatusAsync(HttpStatusCode.Created);
        var customer = (await response.Content.ReadFromJsonAsync<CustomerResponse>(LedgerClient.Json))!;
        response.Headers.Location!.ToString().ShouldEndWith($"/api/v1/customers/{customer.Id}");
        response.Headers.ETag!.Tag.ShouldBe($"\"{customer.Version}\"");
        customer.Email.ShouldBe($"mixed.{localPart}@example.com");
        customer.MaskedNationalId.ShouldMatch(@"^\d{2}\*{7}\d{2}$");
    }

    [Fact]
    public async Task CreateCustomer_WithDuplicateEmail_ReturnsConflict()
    {
        var client = await factory.CreateLedgerClientAsync();
        var email = TestData.UniqueEmail();
        await client.CreateCustomerAsync(TestData.NewCustomer(email: email));

        var response = await client.Http.PostAsJsonAsync("/api/v1/customers", TestData.NewCustomer(email: email.ToUpperInvariant()));

        (await response.ReadProblemAsync(HttpStatusCode.Conflict)).Code().ShouldBe("CUSTOMER_EMAIL_EXISTS");
    }

    [Fact]
    public async Task CreateCustomer_WithInvalidPayload_ReturnsFieldErrors()
    {
        var client = await factory.CreateLedgerClientAsync();

        var response = await client.Http.PostAsJsonAsync("/api/v1/customers", new
        {
            firstName = "",
            lastName = "Kaya",
            email = "not-an-email",
            phoneNumber = "5321112233",
            nationalId = "12345678901",
        });

        var problem = await response.ReadProblemAsync(HttpStatusCode.BadRequest);
        problem.Code().ShouldBe("VALIDATION_FAILED");
        var errors = problem.GetProperty("errors");
        foreach (var field in new[] { "firstName", "email", "phoneNumber", "nationalId" })
        {
            errors.TryGetProperty(field, out _).ShouldBeTrue(field);
        }
    }

    [Fact]
    public async Task UpdateCustomer_UsesETagForOptimisticConcurrency()
    {
        var client = await factory.CreateLedgerClientAsync();
        var customer = await client.CreateCustomerAsync();
        var update = new { firstName = "Updated", lastName = customer.LastName, email = customer.Email, phoneNumber = "+905559998877" };

        var stale = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/customers/{customer.Id}") { Content = JsonContent.Create(update) };
        stale.Headers.TryAddWithoutValidation("If-Match", $"\"{customer.Version + 1}\"");
        var staleResponse = await client.Http.SendAsync(stale);
        (await staleResponse.ReadProblemAsync(HttpStatusCode.PreconditionFailed)).Code().ShouldBe("CUSTOMER_VERSION_MISMATCH");

        var current = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/customers/{customer.Id}") { Content = JsonContent.Create(update) };
        current.Headers.TryAddWithoutValidation("If-Match", $"\"{customer.Version}\"");
        var currentResponse = await client.Http.SendAsync(current);
        await currentResponse.ShouldHaveStatusAsync(HttpStatusCode.OK);

        var updated = (await currentResponse.Content.ReadFromJsonAsync<CustomerResponse>(LedgerClient.Json))!;
        updated.FirstName.ShouldBe("Updated");
        updated.Version.ShouldNotBe(customer.Version);
        currentResponse.Headers.ETag!.Tag.ShouldBe($"\"{updated.Version}\"");
    }

    [Fact]
    public async Task SearchCustomers_MatchesPartialNameCaseInsensitivelyAndPaginates()
    {
        var client = await factory.CreateLedgerClientAsync();
        var sharedLastName = TestData.UniqueName();
        for (var index = 0; index < 3; index++)
        {
            await client.CreateCustomerAsync(TestData.NewCustomer(lastName: sharedLastName));
        }

        var page = await client.GetAsync<PagedResult<CustomerResponse>>(
            $"/api/v1/customers?search={sharedLastName[2..8].ToUpperInvariant()}&page=2&pageSize=2");

        page.TotalCount.ShouldBe(3);
        page.TotalPages.ShouldBe(2);
        page.Items.ShouldHaveSingleItem().LastName.ShouldBe(sharedLastName);
    }

    [Fact]
    public async Task Customer_CanOwnMultipleAccountsInDifferentCurrencies()
    {
        var client = await factory.CreateLedgerClientAsync();
        var customer = await client.CreateCustomerAsync();

        var tryAccount = await client.OpenAccountAsync(customer.Id, Currency.TRY);
        var usdAccount = await client.OpenAccountAsync(customer.Id, Currency.USD);
        var accounts = await client.GetAsync<List<AccountResponse>>($"/api/v1/customers/{customer.Id}/accounts");

        accounts.Select(account => account.Id).ShouldBe([tryAccount.Id, usdAccount.Id]);
        accounts.ShouldAllBe(account => account.Balance == 0m && account.Status == AccountStatus.Active);
        tryAccount.AccountNumber.ShouldMatch(@"^\d{16}$");
        tryAccount.AccountNumber.ShouldNotBe(usdAccount.AccountNumber);
    }

    [Fact]
    public async Task OpenAccount_ForUnknownCustomer_ReturnsNotFound()
    {
        var client = await factory.CreateLedgerClientAsync();

        var response = await client.Http.PostAsJsonAsync($"/api/v1/customers/{Guid.NewGuid()}/accounts", new { currency = "TRY" });

        (await response.ReadProblemAsync(HttpStatusCode.NotFound)).Code().ShouldBe("CUSTOMER_NOT_FOUND");
    }

    [Fact]
    public async Task OpenAccount_WithoutCurrency_IsRejected()
    {
        var client = await factory.CreateLedgerClientAsync();
        var customer = await client.CreateCustomerAsync();

        var response = await client.Http.PostAsJsonAsync($"/api/v1/customers/{customer.Id}/accounts", new { });

        (await response.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("currency", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task InactiveAccount_RejectsMoneyMovementUntilReactivated()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 100m);

        var deactivate = await client.Http.PutAsJsonAsync($"/api/v1/accounts/{account.Id}/status", new { status = "Inactive" });
        await deactivate.ShouldHaveStatusAsync(HttpStatusCode.OK);

        var rejected = await client.DepositAsync(account.Id, 10m);
        var problem = await rejected.ReadProblemAsync(HttpStatusCode.UnprocessableEntity);
        problem.Code().ShouldBe("ACCOUNT_INACTIVE");
        problem.GetProperty("transaction").GetProperty("status").GetString().ShouldBe("Failed");

        var reactivate = await client.Http.PutAsJsonAsync($"/api/v1/accounts/{account.Id}/status", new { status = "Active" });
        await reactivate.ShouldHaveStatusAsync(HttpStatusCode.OK);
        await (await client.DepositAsync(account.Id, 10m)).ShouldHaveStatusAsync(HttpStatusCode.Created);

        (await client.GetAccountAsync(account.Id)).Balance.ShouldBe(110m);
    }
}
