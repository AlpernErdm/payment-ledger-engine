using System.Security.Cryptography;
using PaymentLedger.Application.Abstractions.Identifiers;

namespace PaymentLedger.Infrastructure.Identifiers;

internal sealed class AccountNumberGenerator : IAccountNumberGenerator
{
    public const string Prefix = "40";
    public const int Length = 16;

    public string Generate()
    {
        Span<char> digits = stackalloc char[Length];
        Prefix.AsSpan().CopyTo(digits);

        for (var index = Prefix.Length; index < Length - 1; index++)
        {
            digits[index] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        }

        digits[^1] = (char)('0' + Luhn.ComputeCheckDigit(digits[..^1]));
        return new string(digits);
    }
}
