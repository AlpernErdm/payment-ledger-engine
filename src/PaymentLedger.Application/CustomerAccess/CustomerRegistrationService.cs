using FluentValidation;
using PaymentLedger.Application.Abstractions.Identifiers;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Abstractions.Security;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Application.Customers;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Application.CustomerAccess;

public sealed record RegisterCustomerRequest(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    string NationalId,
    string Password);

public interface ICustomerRegistrationService
{
    Task<Result<CustomerIdentity>> RegisterAsync(RegisterCustomerRequest request, CancellationToken cancellationToken);
}

internal sealed class RegisterCustomerRequestValidator : RequestValidator<RegisterCustomerRequest>
{
    public RegisterCustomerRequestValidator()
    {
        RuleFor(request => request.FirstName).PersonName();
        RuleFor(request => request.LastName).PersonName();
        RuleFor(request => request.Email).CustomerEmail();
        RuleFor(request => request.PhoneNumber).PhoneNumber();
        RuleFor(request => request.NationalId)
            .NotEmpty()
            .Must(TurkishNationalId.IsValid)
            .WithMessage("'National Id' is not a valid Turkish national identity number.");
        RuleFor(request => request.Password).StrongPassword();
    }
}

internal sealed class CustomerRegistrationService(
    ICustomerRepository customers,
    ICustomerLoginRepository logins,
    IAccountRepository accounts,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IAccountNumberGenerator accountNumberGenerator,
    IValidator<RegisterCustomerRequest> validator,
    TimeProvider timeProvider) : ICustomerRegistrationService
{
    public const Currency DefaultAccountCurrency = Currency.TRY;

    public async Task<Result<CustomerIdentity>> RegisterAsync(RegisterCustomerRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateToResultAsync(request, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        var email = Customer.NormalizeEmail(request.Email);
        if (await customers.IsEmailTakenAsync(email, excludedCustomerId: null, cancellationToken))
        {
            return CustomerErrors.EmailAlreadyExists(email);
        }

        if (await customers.IsNationalIdTakenAsync(request.NationalId.Trim(), cancellationToken))
        {
            return CustomerErrors.NationalIdAlreadyExists;
        }

        var now = timeProvider.GetUtcNow();
        var customer = Customer.Create(request.FirstName, request.LastName, email, request.PhoneNumber, request.NationalId, now);
        customers.Add(customer);
        logins.Add(CustomerLogin.Create(customer.Id, passwordHasher.Hash(request.Password), now));
        accounts.Add(Account.Open(customer.Id, accountNumberGenerator.Generate(), DefaultAccountCurrency, now));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CustomerIdentity(customer.Id, customer.Email, $"{customer.FirstName} {customer.LastName}");
    }
}
