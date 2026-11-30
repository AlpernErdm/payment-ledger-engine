namespace PaymentLedger.Application.Accounts;

public static class AccountNumberFormat
{
    public const int Length = 16;

    public static string Normalize(string? accountNumber) =>
        new((accountNumber ?? string.Empty).Where(character => !char.IsWhiteSpace(character)).ToArray());

    public static bool IsValid(string accountNumber) =>
        accountNumber.Length == Length && accountNumber.All(char.IsAsciiDigit);
}
