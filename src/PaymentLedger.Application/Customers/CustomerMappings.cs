using System.Linq.Expressions;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Application.Customers;

public static class CustomerMappings
{
    public static readonly Expression<Func<Customer, CustomerResponse>> Projection = customer => new CustomerResponse(
        customer.Id,
        customer.FirstName,
        customer.LastName,
        customer.Email,
        customer.PhoneNumber,
        TurkishNationalId.Mask(customer.NationalId),
        customer.CreatedAt,
        customer.UpdatedAt,
        customer.Version);

    private static readonly Func<Customer, CustomerResponse> CompiledProjection = Projection.Compile();

    public static CustomerResponse ToResponse(this Customer customer) => CompiledProjection(customer);
}
