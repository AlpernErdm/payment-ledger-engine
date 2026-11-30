namespace PaymentLedger.Infrastructure.Persistence.Queries;

internal static class LikePattern
{
    public static string Contains(string term) => $"%{Escape(term)}%";

    private static string Escape(string term) =>
        term.Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);
}
