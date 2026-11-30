using Microsoft.AspNetCore.Authorization;

namespace PaymentLedger.Api.Security;

public static class Roles
{
    public const string Admin = "admin";
    public const string Operator = "operator";
    public const string Auditor = "auditor";
}

public static class Policies
{
    public const string CustomerManagement = nameof(CustomerManagement);
    public const string TransactionExecution = nameof(TransactionExecution);
    public const string LedgerRead = nameof(LedgerRead);
    public const string Reporting = nameof(Reporting);

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(CustomerManagement, policy => policy.RequireRole(Roles.Admin, Roles.Operator));
        options.AddPolicy(TransactionExecution, policy => policy.RequireRole(Roles.Admin, Roles.Operator));
        options.AddPolicy(LedgerRead, policy => policy.RequireRole(Roles.Admin, Roles.Operator, Roles.Auditor));
        options.AddPolicy(Reporting, policy => policy.RequireRole(Roles.Admin, Roles.Auditor));

        options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    }
}
