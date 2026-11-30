using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PaymentLedger.Application.Abstractions.Identifiers;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Accounts;
using PaymentLedger.Application.Customers;
using PaymentLedger.Application.Reports;
using PaymentLedger.Application.Transactions;
using PaymentLedger.Infrastructure.Identifiers;
using PaymentLedger.Infrastructure.Persistence;
using PaymentLedger.Infrastructure.Persistence.Queries;
using PaymentLedger.Infrastructure.Persistence.Repositories;

namespace PaymentLedger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContextPool<LedgerDbContext>((serviceProvider, builder) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString(DatabaseOptions.ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"Connection string '{DatabaseOptions.ConnectionStringName}' is not configured.");
            var databaseOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            LedgerDbContextConfigurator.Configure(builder, connectionString, databaseOptions);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();

        services.AddScoped<ICustomerQueries, CustomerQueries>();
        services.AddScoped<IAccountQueries, AccountQueries>();
        services.AddScoped<ITransactionQueries, TransactionQueries>();
        services.AddScoped<IReportQueries, ReportQueries>();

        services.AddSingleton<IAccountNumberGenerator, AccountNumberGenerator>();
        services.AddSingleton<ITransactionReferenceGenerator, TransactionReferenceGenerator>();

        return services;
    }

    public static async Task MigrateDatabaseAsync(this IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
