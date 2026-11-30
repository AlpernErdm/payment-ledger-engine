using System.Security.Cryptography;

namespace PaymentLedger.IntegrationTests.Infrastructure;

public static class TestData
{
    private const string Letters = "abcdefghijklmnopqrstuvwxyz";

    public static string UniqueName() =>
        char.ToUpperInvariant(Letters[RandomNumberGenerator.GetInt32(Letters.Length)])
        + new string(RandomNumberGenerator.GetItems<char>(Letters, 9));

    public static string UniqueEmail() => $"customer.{Guid.NewGuid():N}@example.com";

    public static string NationalId()
    {
        var digits = new int[11];
        digits[0] = RandomNumberGenerator.GetInt32(1, 10);
        for (var index = 1; index < 9; index++)
        {
            digits[index] = RandomNumberGenerator.GetInt32(10);
        }

        var odd = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
        var even = digits[1] + digits[3] + digits[5] + digits[7];
        digits[9] = (((odd * 7) - even) % 10 + 10) % 10;
        digits[10] = digits.Take(10).Sum() % 10;

        return string.Concat(digits);
    }

    public static object NewCustomer(string? firstName = null, string? lastName = null, string? email = null) => new
    {
        firstName = firstName ?? UniqueName(),
        lastName = lastName ?? UniqueName(),
        email = email ?? UniqueEmail(),
        phoneNumber = "+905321112233",
        nationalId = NationalId(),
    };
}
