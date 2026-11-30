namespace PaymentLedger.Application.Common;

public static class NameMasking
{
    private const int VisibleCharacters = 2;

    public static string Mask(string firstName, string lastName) =>
        string.Join(' ', $"{firstName} {lastName}".Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(MaskWord));

    private static string MaskWord(string word) =>
        word.Length <= VisibleCharacters
            ? string.Concat(word.AsSpan(0, 1), new string('*', word.Length - 1))
            : string.Concat(word.AsSpan(0, VisibleCharacters), new string('*', word.Length - VisibleCharacters));
}
