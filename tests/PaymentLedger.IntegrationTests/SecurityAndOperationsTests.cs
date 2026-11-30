using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using PaymentLedger.IntegrationTests.Infrastructure;

namespace PaymentLedger.IntegrationTests;

[Collection(LedgerApiCollection.Name)]
public sealed class SecurityAndOperationsTests(LedgerApiFactory factory)
{
    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorizedProblem()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync(new Uri("/api/v1/customers", UriKind.Relative));

        (await response.ReadProblemAsync(HttpStatusCode.Unauthorized)).Code().ShouldBe("UNAUTHORIZED");
    }

    [Fact]
    public async Task TokenEndpoint_WithWrongSecret_ReturnsInvalidClient()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/api/v1/auth/token", new { clientId = "operator", clientSecret = "wrong" });

        (await response.ReadProblemAsync(HttpStatusCode.Unauthorized)).Code().ShouldBe("INVALID_CLIENT");
    }

    [Fact]
    public async Task TamperedToken_IsRejected()
    {
        var client = await factory.CreateLedgerClientAsync();
        var token = client.Http.DefaultRequestHeaders.Authorization!.Parameter!;
        var tampered = factory.CreateClient();
        tampered.DefaultRequestHeaders.Authorization = new("Bearer", token[..^4] + "AAAA");

        var response = await tampered.GetAsync(new Uri("/api/v1/customers", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Auditor_CanReadButCannotMoveMoney()
    {
        var operatorClient = await factory.CreateLedgerClientAsync();
        var auditor = await factory.CreateLedgerClientAsync(LedgerApiFactory.AuditorRole);
        var account = await operatorClient.CreateAccountAsync(initialBalance: 10m);

        var read = await auditor.Http.GetAsync(new Uri($"/api/v1/accounts/{account.Id}", UriKind.Relative));
        var write = await auditor.WithdrawAsync(account.Id, 1m);

        await read.ShouldHaveStatusAsync(HttpStatusCode.OK);
        (await write.ReadProblemAsync(HttpStatusCode.Forbidden)).Code().ShouldBe("FORBIDDEN");
    }

    [Fact]
    public async Task Operator_CannotAccessReports()
    {
        var operatorClient = await factory.CreateLedgerClientAsync();

        var response = await operatorClient.Http.GetAsync(new Uri("/api/v1/reports/statistics", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Responses_CarryCorrelationIdAndSecurityHeaders()
    {
        var client = await factory.CreateLedgerClientAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{Guid.NewGuid()}");
        request.Headers.Add("X-Correlation-Id", "it-correlation-123");

        var response = await client.Http.SendAsync(request);

        var problem = await response.ReadProblemAsync(HttpStatusCode.NotFound);
        problem.GetProperty("correlationId").GetString().ShouldBe("it-correlation-123");
        problem.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
        response.Headers.GetValues("X-Correlation-Id").ShouldBe(["it-correlation-123"]);
        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
    }

    [Fact]
    public async Task UnsafeCorrelationId_IsReplaced()
    {
        var client = await factory.CreateLedgerClientAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.TryAddWithoutValidation("X-Correlation-Id", "bad id <script>alert(1)</script>");

        var response = await client.Http.SendAsync(request);

        response.Headers.GetValues("X-Correlation-Id").Single().ShouldMatch("^[a-f0-9]{32}$");
    }

    [Fact]
    public async Task HealthEndpoints_AreAnonymousAndReportDatabaseReadiness()
    {
        var anonymous = factory.CreateClient();

        (await anonymous.GetAsync(new Uri("/health/live", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await anonymous.GetStringAsync(new Uri("/health/ready", UriKind.Relative))).ShouldBe("Healthy");
    }

    [Fact]
    public async Task OpenApiDocument_IsPublishedOutsideProduction()
    {
        var anonymous = factory.CreateClient();

        var document = await anonymous.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative));

        document.ShouldContain("/api/v1/transactions/transfers");
        document.ShouldContain("\"bearer\"");
    }

    [Fact]
    public async Task MoneyMovementEndpoints_AreRateLimitedPerClient()
    {
        using var limitedFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["RateLimiting:TransactionPermitLimit"] = "3" })));
        var client = new LedgerClient(await factory.CreateAuthenticatedClientAsync(limitedFactory, LedgerApiFactory.OperatorRole));
        var account = await new LedgerClient(await factory.CreateAuthenticatedClientAsync(factory, LedgerApiFactory.OperatorRole))
            .CreateAccountAsync();

        var responses = new List<HttpResponseMessage>();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            responses.Add(await client.DepositAsync(account.Id, 1m));
        }

        responses.Take(3).ShouldAllBe(response => response.StatusCode == HttpStatusCode.Created);
        var rejected = responses.Last();
        (await rejected.ReadProblemAsync(HttpStatusCode.TooManyRequests)).Code().ShouldBe("RATE_LIMITED");
        rejected.Headers.RetryAfter.ShouldNotBeNull();
    }
}
