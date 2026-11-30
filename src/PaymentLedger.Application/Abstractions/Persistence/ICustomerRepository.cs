using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Application.Abstractions.Persistence;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(Guid customerId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid customerId, CancellationToken cancellationToken);

    Task<Customer?> FindByNationalIdAsync(string nationalId, CancellationToken cancellationToken);

    Task<bool> IsEmailTakenAsync(string normalizedEmail, Guid? excludedCustomerId, CancellationToken cancellationToken);

    Task<bool> IsNationalIdTakenAsync(string nationalId, CancellationToken cancellationToken);

    void Add(Customer customer);
}
