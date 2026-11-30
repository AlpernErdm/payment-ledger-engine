using System.Globalization;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Application.Transactions;
using PaymentLedger.UnitTests.Domain;

namespace PaymentLedger.UnitTests.Application;

public sealed class ValidatorTests
{
    [Theory]
    [InlineData("10000000146", true)]
    [InlineData("12345678950", true)]
    [InlineData("12345678901", false)]
    [InlineData("02345678901", false)]
    [InlineData("1234567890", false)]
    [InlineData("1234567890a", false)]
    [InlineData(null, false)]
    public void TurkishNationalId_ValidatesChecksumDigits(string? value, bool expected)
    {
        TurkishNationalId.IsValid(value).ShouldBe(expected);
    }

    [Fact]
    public void TurkishNationalId_MaskKeepsOnlyFirstAndLastTwoDigits()
    {
        TurkishNationalId.Mask("10000000146").ShouldBe("10*******46");
    }

    [Theory]
    [InlineData("10.001")]
    [InlineData("0")]
    [InlineData("-5")]
    public void TransferValidator_RejectsInvalidAmounts(string amount)
    {
        var request = new TransferRequest(Guid.NewGuid(), Guid.NewGuid(), decimal.Parse(amount, CultureInfo.InvariantCulture), null);

        var result = new TransferRequestValidator().Validate(request);

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(TransferRequest.Amount));
    }

    [Fact]
    public void TransferValidator_RejectsDescriptionsLongerThanLimit()
    {
        var request = new TransferRequest(Guid.NewGuid(), Guid.NewGuid(), 1m, new string('x', CommonRules.DescriptionMaxLength + 1));

        new TransferRequestValidator().Validate(request).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void HistoryValidator_RejectsInvertedRangesAndOversizedPages()
    {
        var query = new TransactionHistoryQuery
        {
            From = DomainTestData.Now,
            To = DomainTestData.Now.AddDays(-1),
            MinAmount = 50,
            MaxAmount = 10,
            PageSize = PagedQuery.MaxPageSize + 1,
        };

        var result = new TransactionHistoryQueryValidator().Validate(query);

        result.Errors.Select(error => error.PropertyName)
            .ShouldBe(["PageSize", "From", "MaxAmount"], ignoreOrder: true);
    }

    [Fact]
    public void DateRangeValidator_AcceptsMaximumSpanAndRejectsLonger()
    {
        var validator = new DateRangeValidator();
        var end = DomainTestData.Now;

        validator.Validate(new DateRange(end - DateRange.MaxSpan, end)).IsValid.ShouldBeTrue();
        validator.Validate(new DateRange(end - DateRange.MaxSpan - TimeSpan.FromSeconds(1), end)).IsValid.ShouldBeFalse();
    }
}
