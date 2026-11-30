using System.Globalization;
using PaymentLedger.Domain.Common;

namespace PaymentLedger.UnitTests.Domain;

public sealed class MoneyRulesTests
{
    [Theory]
    [InlineData("0.01", true)]
    [InlineData("1", true)]
    [InlineData("999999999.99", true)]
    [InlineData("1000000000", true)]
    [InlineData("0", false)]
    [InlineData("-0.01", false)]
    [InlineData("10.005", false)]
    [InlineData("1000000000.01", false)]
    public void IsValidTransactionAmount_EnforcesSignPrecisionAndUpperBound(string amount, bool expected)
    {
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);

        MoneyRules.IsValidTransactionAmount(value).ShouldBe(expected);
    }

    [Fact]
    public void DecimalArithmetic_DoesNotLosePrecision()
    {
        var total = Enumerable.Repeat(0.10m, 10).Sum();

        total.ShouldBe(1.00m);
    }
}
