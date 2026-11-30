using FluentValidation;
using PaymentLedger.Application.Common.Validation;

namespace PaymentLedger.Application.Accounts;

internal sealed class OpenAccountRequestValidator : RequestValidator<OpenAccountRequest>
{
    public OpenAccountRequestValidator()
    {
        RuleFor(request => request.Currency).NotNull().IsInEnum();
    }
}

internal sealed class ChangeAccountStatusRequestValidator : RequestValidator<ChangeAccountStatusRequest>
{
    public ChangeAccountStatusRequestValidator()
    {
        RuleFor(request => request.Status).NotNull().IsInEnum();
    }
}
