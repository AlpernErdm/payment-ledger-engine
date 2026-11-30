using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PaymentLedger.Infrastructure.Persistence;

public sealed class DesignTimeLedgerDbContextFactory : IDesignTimeDbContextFactory<LedgerDbContext>
{
    private const string DesignTimeConnectionString =
        "Host=localhost;Port=5434;Database=payment_ledger;Username=ledger;Password=ledger";

    public LedgerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Ledger") ?? DesignTimeConnectionString;
        var builder = new DbContextOptionsBuilder<LedgerDbContext>();
        LedgerDbContextConfigurator.Configure(builder, connectionString, new DatabaseOptions());
        return new LedgerDbContext(builder.Options);
    }
}
