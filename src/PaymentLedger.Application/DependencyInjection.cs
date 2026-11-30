using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PaymentLedger.Application.Accounts;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.CustomerAccess;
using PaymentLedger.Application.Customers;
using PaymentLedger.Application.Reports;
using PaymentLedger.Application.Transactions;

namespace PaymentLedger.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(
            typeof(DependencyInjection).Assembly,
            ServiceLifetime.Singleton,
            includeInternalTypes: true);

        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<AccessGuard>();
        services.AddScoped<ICustomerAccessService, CustomerAccessService>();
        services.AddScoped<ICustomerRegistrationService, CustomerRegistrationService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<ITransactionQueryService, TransactionQueryService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
