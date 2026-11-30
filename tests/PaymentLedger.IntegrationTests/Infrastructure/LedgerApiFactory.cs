using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace PaymentLedger.IntegrationTests.Infrastructure;

public sealed class LedgerApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminRole = "admin";
    public const string OperatorRole = "operator";
    public const string AuditorRole = "auditor";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("payment_ledger_tests")
        .Build();

    private readonly ConcurrentDictionary<string, string> _tokens = new();

    public string ConnectionString => _database.GetConnectionString();

    public static string SecretFor(string clientId) => $"{clientId}-integration-secret";

    public async Task<LedgerClient> CreateLedgerClientAsync(string clientId = OperatorRole) =>
        new(await CreateAuthenticatedClientAsync(this, clientId));

    public async Task<HttpClient> CreateAuthenticatedClientAsync(WebApplicationFactory<Program> factory, string clientId)
    {
        var client = factory.CreateClient();
        var token = _tokens.TryGetValue(clientId, out var cached) ? cached : await RequestTokenAsync(client, clientId);
        _tokens[clientId] = token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task InitializeAsync() => await _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(Settings()));
    }

    private Dictionary<string, string?> Settings()
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Ledger"] = ConnectionString,
            ["Database:ApplyMigrationsOnStartup"] = "true",
            ["Authentication:Jwt:SigningKey"] = "integration-tests-signing-key-0123456789abcdef",
            ["RateLimiting:GlobalPermitLimit"] = "100000",
            ["RateLimiting:TransactionPermitLimit"] = "100000",
            ["RateLimiting:TokenPermitLimit"] = "1000",
            ["Serilog:MinimumLevel:Default"] = "Error",
        };

        string[] clients = [AdminRole, OperatorRole, AuditorRole];
        for (var index = 0; index < clients.Length; index++)
        {
            settings[$"Authentication:Clients:{index}:ClientId"] = clients[index];
            settings[$"Authentication:Clients:{index}:ClientSecretHash"] = Sha256Hex(SecretFor(clients[index]));
            settings[$"Authentication:Clients:{index}:Roles:0"] = clients[index];
        }

        return settings;
    }

    private static async Task<string> RequestTokenAsync(HttpClient client, string clientId)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/token",
            new { clientId, clientSecret = SecretFor(clientId) });
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<TokenPayload>();
        return token!.AccessToken;
    }

    private static string Sha256Hex(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private sealed record TokenPayload(string AccessToken);
}

[CollectionDefinition(Name)]
public sealed class LedgerApiCollection : ICollectionFixture<LedgerApiFactory>
{
    public const string Name = "Ledger API";
}
