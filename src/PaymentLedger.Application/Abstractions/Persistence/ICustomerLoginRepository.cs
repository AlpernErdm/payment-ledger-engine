using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Application.Abstractions.Persistence;

public interface ICustomerLoginRepository
{
    Task<bool> ExistsAsync(Guid customerId, CancellationToken cancellationToken);

    Task<CustomerLogin?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    void Add(CustomerLogin login);
}
