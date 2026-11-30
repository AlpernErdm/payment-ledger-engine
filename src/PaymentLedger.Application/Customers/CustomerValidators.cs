using FluentValidation;
using PaymentLedger.Application.Common.Validation;

namespace PaymentLedger.Application.Customers;

internal static class CustomerRules
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 254;
    public const int SearchMaxLength = 100;

    public static IRuleBuilderOptions<T, string> PersonName<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty()
            .MaximumLength(NameMaxLength)
            .Matches(@"^\p{L}[\p{L}\s'.\-]*$")
            .WithMessage("'{PropertyName}' may only contain letters, spaces, apostrophes, dots and hyphens.");

    public static IRuleBuilderOptions<T, string> CustomerEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(EmailMaxLength).EmailAddress();

    public static IRuleBuilderOptions<T, string> PhoneNumber<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty()
            .Matches(@"^\+[1-9]\d{7,14}$")
            .WithMessage("'{PropertyName}' must be in E.164 format, e.g. +905321234567.");
}

internal sealed class CreateCustomerRequestValidator : AbstractValidator<CreateCustomerRequest>
{
    public CreateCustomerRequestValidator()
    {
        RuleFor(request => request.FirstName).PersonName();
        RuleFor(request => request.LastName).PersonName();
        RuleFor(request => request.Email).CustomerEmail();
        RuleFor(request => request.PhoneNumber).PhoneNumber();
        RuleFor(request => request.NationalId)
            .NotEmpty()
            .Must(TurkishNationalId.IsValid)
            .WithMessage("'National Id' is not a valid Turkish national identity number.");
    }
}

internal sealed class UpdateCustomerRequestValidator : AbstractValidator<UpdateCustomerRequest>
{
    public UpdateCustomerRequestValidator()
    {
        RuleFor(request => request.FirstName).PersonName();
        RuleFor(request => request.LastName).PersonName();
        RuleFor(request => request.Email).CustomerEmail();
        RuleFor(request => request.PhoneNumber).PhoneNumber();
    }
}

internal sealed class CustomerSearchQueryValidator : AbstractValidator<CustomerSearchQuery>
{
    public CustomerSearchQueryValidator()
    {
        this.Paging();
        RuleFor(query => query.Search).MaximumLength(CustomerRules.SearchMaxLength);
    }
}
