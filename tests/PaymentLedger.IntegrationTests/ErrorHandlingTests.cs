using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Customers;
using PaymentLedger.IntegrationTests.Infrastructure;

namespace PaymentLedger.IntegrationTests;

[Collection(LedgerApiCollection.Name)]
public sealed class ErrorHandlingTests(LedgerApiFactory factory)
{
    [Fact]
    public async Task UnexpectedFailure_ReturnsGenericProblemWithoutLeakingInternals()
    {
        using var faultyFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<ICustomerQueries, ExplodingCustomerQueries>()));
        var client = await factory.CreateAuthenticatedClientAsync(faultyFactory, LedgerApiFactory.OperatorRole);

        var response = await client.GetAsync(new Uri($"/api/v1/customers/{Guid.NewGuid()}", UriKind.Relative));

        var problem = await response.ReadProblemAsync(HttpStatusCode.InternalServerError);
        problem.Code().ShouldBe("INTERNAL_ERROR");
        problem.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
        problem.GetRawText().ShouldNotContain(ExplodingCustomerQueries.SecretMessage);
    }

    [Fact]
    public async Task ConcurrentCustomerCreationWithSameEmail_OnlyOneSucceeds()
    {
        var client = await factory.CreateLedgerClientAsync();
        var email = TestData.UniqueEmail();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            client.Http.PostAsJsonAsync("/api/v1/customers", TestData.NewCustomer(email: email))));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        foreach (var rejected in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            (await rejected.ReadProblemAsync(HttpStatusCode.Conflict)).Code()
                .ShouldBeOneOf("CUSTOMER_EMAIL_EXISTS", "DUPLICATE_RESOURCE");
        }
    }

    [Fact]
    public async Task UpdateCustomer_WithMalformedIfMatch_ReturnsBadRequest()
    {
        var client = await factory.CreateLedgerClientAsync();
        var customer = await client.CreateCustomerAsync();
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/customers/{customer.Id}")
        {
            Content = JsonContent.Create(new { firstName = "Ali", lastName = "Kaya", email = customer.Email, phoneNumber = customer.PhoneNumber }),
        };
        request.Headers.TryAddWithoutValidation("If-Match", "\"not-a-version\"");

        var response = await client.Http.SendAsync(request);

        (await response.ReadProblemAsync(HttpStatusCode.BadRequest)).Code().ShouldBe("INVALID_IF_MATCH");
    }

    [Theory]
    [InlineData("W/\"{0}\"")]
    [InlineData("*")]
    public async Task UpdateCustomer_AcceptsWeakAndWildcardEntityTags(string ifMatchFormat)
    {
        var client = await factory.CreateLedgerClientAsync();
        var customer = await client.CreateCustomerAsync();
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/customers/{customer.Id}")
        {
            Content = JsonContent.Create(new { firstName = "Ali", lastName = "Kaya", email = customer.Email, phoneNumber = customer.PhoneNumber }),
        };
        request.Headers.TryAddWithoutValidation("If-Match", string.Format(CultureInfo.InvariantCulture, ifMatchFormat, customer.Version));

        var response = await client.Http.SendAsync(request);

        await response.ShouldHaveStatusAsync(HttpStatusCode.OK);
    }

    private sealed class ExplodingCustomerQueries : ICustomerQueries
    {
        public const string SecretMessage = "connection string password=hunter2";

        public Task<CustomerResponse?> GetByIdAsync(Guid customerId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(SecretMessage);

        public Task<PagedResult<CustomerResponse>> SearchAsync(CustomerSearchQuery query, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(SecretMessage);
    }
}
