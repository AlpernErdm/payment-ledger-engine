using PaymentLedger.Application.Common;

namespace PaymentLedger.Application.Customers;

public interface ICustomerQueries
{
    Task<CustomerResponse?> GetByIdAsync(Guid customerId, CancellationToken cancellationToken);

    Task<PagedResult<CustomerResponse>> SearchAsync(CustomerSearchQuery query, CancellationToken cancellationToken);
}
