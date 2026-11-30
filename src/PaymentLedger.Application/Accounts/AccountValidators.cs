using FluentValidation;

namespace PaymentLedger.Application.Accounts;

internal sealed class OpenAccountRequestValidator : AbstractValidator<OpenAccountRequest>
{
    public OpenAccountRequestValidator()
    {
        RuleFor(request => request.Currency).NotNull().IsInEnum();
    }
}

internal sealed class ChangeAccountStatusRequestValidator : AbstractValidator<ChangeAccountStatusRequest>
{
    public ChangeAccountStatusRequestValidator()
    {
        RuleFor(request => request.Status).NotNull().IsInEnum();
    }
}
