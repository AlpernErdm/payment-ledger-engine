using Microsoft.AspNetCore.Authorization;

namespace PaymentLedger.Api.Security;

public static class Roles
{
    public const string Admin = "admin";
    public const string Operator = "operator";
    public const string Auditor = "auditor";
    public const string Customer = "customer";
}

public static class Policies
{
    public const string CustomerManagement = nameof(CustomerManagement);
    public const string CustomerDirectory = nameof(CustomerDirectory);
    public const string AccountOpening = nameof(AccountOpening);
    public const string TransactionExecution = nameof(TransactionExecution);
    public const string LedgerRead = nameof(LedgerRead);
    public const string StatementRead = nameof(StatementRead);
    public const string Reporting = nameof(Reporting);

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(CustomerManagement, policy => policy.RequireRole(Roles.Admin, Roles.Operator));
        options.AddPolicy(CustomerDirectory, policy => policy.RequireRole(Roles.Admin, Roles.Operator, Roles.Auditor));
        options.AddPolicy(AccountOpening, policy => policy.RequireRole(Roles.Admin, Roles.Operator, Roles.Customer));
        options.AddPolicy(TransactionExecution, policy => policy.RequireRole(Roles.Admin, Roles.Operator, Roles.Customer));
        options.AddPolicy(LedgerRead, policy => policy.RequireRole(Roles.Admin, Roles.Operator, Roles.Auditor, Roles.Customer));
        options.AddPolicy(StatementRead, policy => policy.RequireRole(Roles.Admin, Roles.Auditor, Roles.Customer));
        options.AddPolicy(Reporting, policy => policy.RequireRole(Roles.Admin, Roles.Auditor));

        options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    }
}
