using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PaymentLedger.Application.CustomerAccess;

namespace PaymentLedger.Api.Security;

public sealed record TokenRequest(string? ClientId, string? ClientSecret);

public sealed record AccessTokenResponse(string AccessToken, string TokenType, int ExpiresIn);

public interface IAccessTokenIssuer
{
    AccessTokenResponse? Issue(string? clientId, string? clientSecret);

    AccessTokenResponse IssueForCustomer(CustomerIdentity customer);
}

internal sealed class AccessTokenIssuer(
    IOptions<JwtOptions> jwtOptions,
    IOptions<ApiClientsOptions> clientOptions,
    TimeProvider timeProvider) : IAccessTokenIssuer
{
    public const string SubjectClaim = "sub";
    public const string RoleClaim = "role";
    public const string CustomerIdClaim = "customer_id";
    public const string NameClaim = "name";

    private readonly JsonWebTokenHandler _tokenHandler = new();

    public AccessTokenResponse? Issue(string? clientId, string? clientSecret)
    {
        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret))
        {
            return null;
        }

        var client = clientOptions.Value.Clients.FirstOrDefault(candidate => candidate.ClientId == clientId);
        if (client is null || !SecretMatches(client.ClientSecretHash, clientSecret))
        {
            return null;
        }

        var claims = new List<Claim> { new(SubjectClaim, client.ClientId) };
        claims.AddRange(client.Roles.Select(role => new Claim(RoleClaim, role)));
        return CreateToken(claims);
    }

    public AccessTokenResponse IssueForCustomer(CustomerIdentity customer) =>
        CreateToken(
        [
            new Claim(SubjectClaim, $"customer:{customer.CustomerId}"),
            new Claim(RoleClaim, Roles.Customer),
            new Claim(CustomerIdClaim, customer.CustomerId.ToString()),
            new Claim(NameClaim, customer.FullName),
        ]);

    private AccessTokenResponse CreateToken(IEnumerable<Claim> claims)
    {
        var jwt = jwtOptions.Value;
        var now = timeProvider.GetUtcNow();
        var lifetime = TimeSpan.FromMinutes(jwt.AccessTokenLifetimeMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = now.Add(lifetime).UtcDateTime,
            SigningCredentials = new SigningCredentials(CreateSigningKey(jwt.SigningKey), SecurityAlgorithms.HmacSha256),
        };

        return new AccessTokenResponse(_tokenHandler.CreateToken(descriptor), "Bearer", (int)lifetime.TotalSeconds);
    }

    public static SymmetricSecurityKey CreateSigningKey(string signingKey) => new(Encoding.UTF8.GetBytes(signingKey));

    public static string HashSecret(string secret) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    private static bool SecretMatches(string expectedHash, string providedSecret) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expectedHash.ToLowerInvariant()),
            Encoding.ASCII.GetBytes(HashSecret(providedSecret)));
}
