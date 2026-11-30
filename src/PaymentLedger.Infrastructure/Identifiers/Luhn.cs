namespace PaymentLedger.Infrastructure.Identifiers;

internal static class Luhn
{
    public static int ComputeCheckDigit(ReadOnlySpan<char> payload)
    {
        var sum = 0;
        var doubleDigit = true;

        for (var index = payload.Length - 1; index >= 0; index--)
        {
            var digit = payload[index] - '0';
            if (doubleDigit)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
            doubleDigit = !doubleDigit;
        }

        return (10 - (sum % 10)) % 10;
    }

    public static bool IsValid(string number) =>
        number.Length > 1
        && number.All(char.IsAsciiDigit)
        && ComputeCheckDigit(number.AsSpan(0, number.Length - 1)) == number[^1] - '0';
}
