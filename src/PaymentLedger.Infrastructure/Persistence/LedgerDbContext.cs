using Microsoft.EntityFrameworkCore;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Customers;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Infrastructure.Persistence;

public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public const int MoneyPrecision = 19;
    public const int MoneyScale = 4;
    public const int EnumMaxLength = 16;
    public const int CurrencyLength = 3;

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<CustomerLogin> CustomerLogins => Set<CustomerLogin>();

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LedgerDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(MoneyPrecision, MoneyScale);
        configurationBuilder.Properties<Currency>().HaveConversion<string>().HaveMaxLength(CurrencyLength);
        configurationBuilder.Properties<AccountStatus>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<TransactionType>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<TransactionStatus>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<EntryDirection>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
    }
}
