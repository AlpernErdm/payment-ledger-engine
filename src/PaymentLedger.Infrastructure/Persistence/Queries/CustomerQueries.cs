using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Customers;

namespace PaymentLedger.Infrastructure.Persistence.Queries;

internal sealed class CustomerQueries(LedgerDbContext dbContext) : ICustomerQueries
{
    public Task<CustomerResponse?> GetByIdAsync(Guid customerId, CancellationToken cancellationToken) =>
        dbContext.Customers
            .AsNoTracking()
            .Where(customer => customer.Id == customerId)
            .Select(CustomerMappings.Projection)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<CustomerResponse>> SearchAsync(
        CustomerSearchQuery query,
        CancellationToken cancellationToken)
    {
        var customers = dbContext.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = LikePattern.Contains(query.Search.Trim());
            customers = customers.Where(customer =>
                EF.Functions.ILike(customer.FirstName + " " + customer.LastName, pattern)
                || EF.Functions.ILike(customer.Email, pattern));
        }

        var totalCount = await customers.LongCountAsync(cancellationToken);
        var items = await customers
            .OrderByDescending(customer => customer.CreatedAt)
            .ThenBy(customer => customer.Id)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .Select(CustomerMappings.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResult<CustomerResponse>(items, query.Page, query.PageSize, totalCount);
    }
}
