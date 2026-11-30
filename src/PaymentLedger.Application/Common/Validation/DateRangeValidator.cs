using FluentValidation;

namespace PaymentLedger.Application.Common.Validation;

internal sealed class DateRangeValidator : AbstractValidator<DateRange>
{
    public DateRangeValidator()
    {
        RuleFor(range => range.From)
            .LessThan(range => range.To)
            .WithMessage("'from' must be earlier than 'to'.");

        RuleFor(range => range.To)
            .Must((range, to) => to - range.From <= DateRange.MaxSpan)
            .WithMessage($"The date range cannot be longer than {DateRange.MaxSpan.TotalDays} days.");
    }
}
