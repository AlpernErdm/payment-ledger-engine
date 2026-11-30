namespace PaymentLedger.Domain.Common;

public static class MoneyRules
{
    public const int DecimalPlaces = 2;

    public const decimal MaxTransactionAmount = 1_000_000_000m;

    public static bool HasValidPrecision(decimal amount) => decimal.Round(amount, DecimalPlaces) == amount;

    public static bool IsValidTransactionAmount(decimal amount) =>
        amount > 0 && amount <= MaxTransactionAmount && HasValidPrecision(amount);

    public static void EnsureValidTransactionAmount(decimal amount, string paramName)
    {
        if (!IsValidTransactionAmount(amount))
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                amount,
                $"Amount must be greater than zero, at most {MaxTransactionAmount} and have at most {DecimalPlaces} decimal places.");
        }
    }
}
