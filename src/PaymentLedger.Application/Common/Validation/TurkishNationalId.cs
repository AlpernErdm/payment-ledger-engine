namespace PaymentLedger.Application.Common.Validation;

public static class TurkishNationalId
{
    public const int Length = 11;

    public static bool IsValid(string? value)
    {
        if (value is null || value.Length != Length || value[0] == '0' || !value.All(char.IsAsciiDigit))
        {
            return false;
        }

        var digits = value.Select(character => character - '0').ToArray();
        var oddPositionSum = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
        var evenPositionSum = digits[1] + digits[3] + digits[5] + digits[7];

        var tenthDigit = Modulo10((oddPositionSum * 7) - evenPositionSum);
        var eleventhDigit = Modulo10(digits.Take(10).Sum());

        return digits[9] == tenthDigit && digits[10] == eleventhDigit;
    }

    public static string Mask(string nationalId) =>
        nationalId.Length <= 4
            ? new string('*', nationalId.Length)
            : string.Concat(nationalId.AsSpan(0, 2), new string('*', nationalId.Length - 4), nationalId.AsSpan(nationalId.Length - 2));

    private static int Modulo10(int value) => ((value % 10) + 10) % 10;
}
