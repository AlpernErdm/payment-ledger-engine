using Microsoft.AspNetCore.Identity;
using PaymentLedger.Domain.Customers;
using IApplicationPasswordHasher = PaymentLedger.Application.Abstractions.Security.IPasswordHasher;

namespace PaymentLedger.Infrastructure.Security;

internal sealed class IdentityPasswordHasher : IApplicationPasswordHasher
{
    private readonly PasswordHasher<CustomerLogin> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(null!, passwordHash, password) is not PasswordVerificationResult.Failed;
}
