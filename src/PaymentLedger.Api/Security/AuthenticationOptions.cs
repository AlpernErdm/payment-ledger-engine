using System.ComponentModel.DataAnnotations;

namespace PaymentLedger.Api.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Authentication:Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    [MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 1440)]
    public int AccessTokenLifetimeMinutes { get; init; } = 60;
}

public sealed class ApiClientsOptions
{
    public const string SectionName = "Authentication";

    public IReadOnlyList<ApiClient> Clients { get; init; } = [];
}

public sealed class ApiClient
{
    public string ClientId { get; init; } = string.Empty;

    public string ClientSecretHash { get; init; } = string.Empty;

    public IReadOnlyList<string> Roles { get; init; } = [];
}
