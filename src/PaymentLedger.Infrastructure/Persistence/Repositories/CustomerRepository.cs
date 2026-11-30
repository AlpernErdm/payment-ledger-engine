using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Infrastructure.Persistence.Repositories;

internal sealed class CustomerRepository(LedgerDbContext dbContext) : ICustomerRepository
{
    public Task<Customer?> GetByIdAsync(Guid customerId, CancellationToken cancellationToken) =>
        dbContext.Customers.SingleOrDefaultAsync(customer => customer.Id == customerId, cancellationToken);

    public Task<bool> ExistsAsync(Guid customerId, CancellationToken cancellationToken) =>
        dbContext.Customers.AnyAsync(customer => customer.Id == customerId, cancellationToken);

    public Task<Customer?> FindByNationalIdAsync(string nationalId, CancellationToken cancellationToken) =>
        dbContext.Customers.AsNoTracking().SingleOrDefaultAsync(customer => customer.NationalId == nationalId, cancellationToken);

    public Task<bool> IsEmailTakenAsync(
        string normalizedEmail,
        Guid? excludedCustomerId,
        CancellationToken cancellationToken) =>
        dbContext.Customers.AnyAsync(
            customer => customer.Email == normalizedEmail && customer.Id != excludedCustomerId,
            cancellationToken);

    public Task<bool> IsNationalIdTakenAsync(string nationalId, CancellationToken cancellationToken) =>
        dbContext.Customers.AnyAsync(customer => customer.NationalId == nationalId, cancellationToken);

    public void Add(Customer customer) => dbContext.Customers.Add(customer);
}
