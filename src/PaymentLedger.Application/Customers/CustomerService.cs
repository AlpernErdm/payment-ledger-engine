using FluentValidation;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Application.Customers;

public interface ICustomerService
{
    Task<Result<CustomerResponse>> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken);

    Task<Result<CustomerResponse>> UpdateAsync(
        Guid customerId,
        UpdateCustomerRequest request,
        uint? expectedVersion,
        CancellationToken cancellationToken);

    Task<Result<CustomerResponse>> GetByIdAsync(Guid customerId, CancellationToken cancellationToken);

    Task<Result<PagedResult<CustomerResponse>>> SearchAsync(CustomerSearchQuery query, CancellationToken cancellationToken);
}

internal sealed class CustomerService(
    ICustomerRepository customers,
    ICustomerQueries customerQueries,
    IUnitOfWork unitOfWork,
    IValidator<CreateCustomerRequest> createValidator,
    IValidator<UpdateCustomerRequest> updateValidator,
    IValidator<CustomerSearchQuery> searchValidator,
    AccessGuard accessGuard,
    TimeProvider timeProvider) : ICustomerService
{
    public async Task<Result<CustomerResponse>> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var validation = await createValidator.ValidateToResultAsync(request, cancellationToken);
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

        var customer = Customer.Create(
            request.FirstName,
            request.LastName,
            email,
            request.PhoneNumber,
            request.NationalId,
            timeProvider.GetUtcNow());

        customers.Add(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return customer.ToResponse();
    }

    public async Task<Result<CustomerResponse>> UpdateAsync(
        Guid customerId,
        UpdateCustomerRequest request,
        uint? expectedVersion,
        CancellationToken cancellationToken)
    {
        var validation = await updateValidator.ValidateToResultAsync(request, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        var customer = await customers.GetByIdAsync(customerId, cancellationToken);
        if (customer is null)
        {
            return CustomerErrors.NotFound(customerId);
        }

        if (expectedVersion is not null && customer.Version != expectedVersion)
        {
            return CustomerErrors.VersionMismatch(customerId);
        }

        var email = Customer.NormalizeEmail(request.Email);
        if (email != customer.Email && await customers.IsEmailTakenAsync(email, customerId, cancellationToken))
        {
            return CustomerErrors.EmailAlreadyExists(email);
        }

        customer.UpdateProfile(request.FirstName, request.LastName, email, request.PhoneNumber, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return customer.ToResponse();
    }

    public async Task<Result<CustomerResponse>> GetByIdAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var customer = accessGuard.CanAccessCustomer(customerId)
            ? await customerQueries.GetByIdAsync(customerId, cancellationToken)
            : null;
        return customer is null ? CustomerErrors.NotFound(customerId) : customer;
    }

    public async Task<Result<PagedResult<CustomerResponse>>> SearchAsync(
        CustomerSearchQuery query,
        CancellationToken cancellationToken)
    {
        var validation = await searchValidator.ValidateToResultAsync(query, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        return await customerQueries.SearchAsync(query, cancellationToken);
    }
}
