using FluentValidation;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Domain.Common;

namespace PaymentLedger.Application.CustomerAccess;

public sealed record ActivateDigitalBankingRequest(string NationalId, string Email, string Password);

public sealed record CustomerSignInRequest(string Email, string Password);

public sealed record CustomerIdentity(Guid CustomerId, string Email, string FullName);

public static class CustomerAccessErrors
{
    public static readonly Error ActivationRejected = Error.BusinessRule(
        "DIGITAL_BANKING_ACTIVATION_REJECTED",
        "The national id and e-mail do not match a customer record.");

    public static readonly Error AlreadyActivated = Error.Conflict(
        "DIGITAL_BANKING_ALREADY_ACTIVE",
        "Digital banking is already active for this customer.");

    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "INVALID_CREDENTIALS",
        "The e-mail or password is incorrect.");

    public static Error LockedOut(DateTimeOffset until) => Error.Unauthorized(
        "SIGN_IN_LOCKED",
        $"Too many failed attempts. Signing in is locked until {until:O}.");
}

internal static class PasswordPolicy
{
    public const int MinLength = 10;
    public const int MaxLength = 128;

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty()
            .Length(MinLength, MaxLength)
            .Must(password => password.Any(char.IsUpper) && password.Any(char.IsLower) && password.Any(char.IsDigit))
            .WithMessage("Password must contain upper-case, lower-case letters and digits.");
}

internal sealed class ActivateDigitalBankingRequestValidator : RequestValidator<ActivateDigitalBankingRequest>
{
    public ActivateDigitalBankingRequestValidator()
    {
        RuleFor(request => request.NationalId).NotEmpty().Must(TurkishNationalId.IsValid)
            .WithMessage("'National Id' is not a valid Turkish national identity number.");
        RuleFor(request => request.Email).NotEmpty().EmailAddress();
        RuleFor(request => request.Password).StrongPassword();
    }
}

internal sealed class CustomerSignInRequestValidator : RequestValidator<CustomerSignInRequest>
{
    public CustomerSignInRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty();
        RuleFor(request => request.Password).NotEmpty().MaximumLength(PasswordPolicy.MaxLength);
    }
}
