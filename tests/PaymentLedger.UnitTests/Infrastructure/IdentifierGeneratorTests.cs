using System.Text.RegularExpressions;
using PaymentLedger.Infrastructure.Identifiers;
using PaymentLedger.UnitTests.Domain;

namespace PaymentLedger.UnitTests.Infrastructure;

public sealed partial class IdentifierGeneratorTests
{
    [Fact]
    public void AccountNumber_HasPrefixLengthAndValidLuhnCheckDigit()
    {
        var generator = new AccountNumberGenerator();

        var numbers = Enumerable.Range(0, 500).Select(_ => generator.Generate()).ToList();

        numbers.ShouldAllBe(number =>
            number.Length == AccountNumberGenerator.Length
            && number.StartsWith(AccountNumberGenerator.Prefix, StringComparison.Ordinal)
            && Luhn.IsValid(number));
        numbers.Distinct().Count().ShouldBe(numbers.Count);
    }

    [Theory]
    [InlineData("79927398713", true)]
    [InlineData("79927398710", false)]
    [InlineData("4000000000000002", true)]
    public void Luhn_ValidatesKnownNumbers(string number, bool expected)
    {
        Luhn.IsValid(number).ShouldBe(expected);
    }

    [Fact]
    public void TransactionReference_EncodesDateAndUsesUnambiguousAlphabet()
    {
        var generator = new TransactionReferenceGenerator();

        var references = Enumerable.Range(0, 1000).Select(_ => generator.Generate(DomainTestData.Now)).ToList();

        references.ShouldAllBe(reference => ReferenceFormat().IsMatch(reference));
        references.Distinct().Count().ShouldBe(references.Count);
    }

    [GeneratedRegex("^TX20261130[0-9A-HJKMNP-TV-Z]{10}$")]
    private static partial Regex ReferenceFormat();
}
