using System.Globalization;
using System.Security.Cryptography;
using PaymentLedger.Application.Abstractions.Identifiers;

namespace PaymentLedger.Infrastructure.Identifiers;

internal sealed class TransactionReferenceGenerator : ITransactionReferenceGenerator
{
    public const string Prefix = "TX";
    public const int RandomPartLength = 10;
    private const string CrockfordBase32Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public string Generate(DateTimeOffset timestamp)
    {
        var datePart = timestamp.UtcDateTime.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var randomPart = RandomNumberGenerator.GetItems<char>(CrockfordBase32Alphabet, RandomPartLength);
        return string.Concat(Prefix, datePart, new string(randomPart));
    }
}
