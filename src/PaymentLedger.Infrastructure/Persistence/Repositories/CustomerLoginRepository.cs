using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Infrastructure.Persistence.Repositories;

internal sealed class CustomerLoginRepository(LedgerDbContext dbContext) : ICustomerLoginRepository
{
    public Task<bool> ExistsAsync(Guid customerId, CancellationToken cancellationToken) =>
        dbContext.CustomerLogins.AnyAsync(login => login.CustomerId == customerId, cancellationToken);

    public Task<CustomerLogin?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        (from login in dbContext.CustomerLogins
         join customer in dbContext.Customers on login.CustomerId equals customer.Id
         where customer.Email == normalizedEmail
         select login).SingleOrDefaultAsync(cancellationToken);

    public void Add(CustomerLogin login) => dbContext.CustomerLogins.Add(login);
}
