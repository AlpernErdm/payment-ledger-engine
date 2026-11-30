using FluentValidation;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Abstractions.Security;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Application.CustomerAccess;

public interface ICustomerAccessService
{
    Task<Result> ActivateAsync(ActivateDigitalBankingRequest request, CancellationToken cancellationToken);

    Task<Result<CustomerIdentity>> SignInAsync(CustomerSignInRequest request, CancellationToken cancellationToken);
}

internal sealed class CustomerAccessService(
    ICustomerRepository customers,
    ICustomerLoginRepository logins,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IValidator<ActivateDigitalBankingRequest> activationValidator,
    IValidator<CustomerSignInRequest> signInValidator,
    TimeProvider timeProvider) : ICustomerAccessService
{
    private readonly Lazy<string> _timingEqualizerHash = new(() => passwordHasher.Hash(Guid.NewGuid().ToString("N")));

    public async Task<Result> ActivateAsync(ActivateDigitalBankingRequest request, CancellationToken cancellationToken)
    {
        var validation = await activationValidator.ValidateToResultAsync(request, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        var customer = await customers.FindByNationalIdAsync(request.NationalId.Trim(), cancellationToken);
        if (customer is null || customer.Email != Customer.NormalizeEmail(request.Email))
        {
            return CustomerAccessErrors.ActivationRejected;
        }

        if (await logins.ExistsAsync(customer.Id, cancellationToken))
        {
            return CustomerAccessErrors.AlreadyActivated;
        }

        logins.Add(CustomerLogin.Create(customer.Id, passwordHasher.Hash(request.Password), timeProvider.GetUtcNow()));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<CustomerIdentity>> SignInAsync(CustomerSignInRequest request, CancellationToken cancellationToken)
    {
        var validation = await signInValidator.ValidateToResultAsync(request, cancellationToken);
        if (validation.IsFailure)
        {
            return CustomerAccessErrors.InvalidCredentials;
        }

        var email = Customer.NormalizeEmail(request.Email);
        var login = await logins.FindByEmailAsync(email, cancellationToken);
        if (login is null)
        {
            passwordHasher.Verify(_timingEqualizerHash.Value, request.Password);
            return CustomerAccessErrors.InvalidCredentials;
        }

        var now = timeProvider.GetUtcNow();
        if (login.IsLockedOut(now))
        {
            return CustomerAccessErrors.LockedOut(login.LockedUntil!.Value);
        }

        if (!passwordHasher.Verify(login.PasswordHash, request.Password))
        {
            login.RecordFailedAttempt(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return login.IsLockedOut(now)
                ? CustomerAccessErrors.LockedOut(login.LockedUntil!.Value)
                : CustomerAccessErrors.InvalidCredentials;
        }

        login.RecordSuccessfulSignIn(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var customer = await customers.GetByIdAsync(login.CustomerId, cancellationToken);
        return new CustomerIdentity(login.CustomerId, email, customer is null ? email : $"{customer.FirstName} {customer.LastName}");
    }
}
