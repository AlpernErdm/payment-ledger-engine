using FluentValidation;

namespace PaymentLedger.Application.Common.Validation;

internal abstract class RequestValidator<T> : AbstractValidator<T>
{
    protected RequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
    }
}
