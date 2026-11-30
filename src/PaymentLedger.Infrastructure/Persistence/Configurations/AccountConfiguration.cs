using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Infrastructure.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts", table =>
        {
            table.HasCheckConstraint("ck_accounts_balance_non_negative", "balance >= 0");
            table.HasCheckConstraint("ck_accounts_currency", CheckConstraints.AllowedValues<Currency>("currency"));
            table.HasCheckConstraint("ck_accounts_status", CheckConstraints.AllowedValues<AccountStatus>("status"));
        });

        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id).ValueGeneratedNever();

        builder.Property(account => account.AccountNumber).HasMaxLength(20).IsRequired();
        builder.Property(account => account.Balance).IsRequired();
        builder.Property(account => account.CreatedAt).IsRequired();
        builder.Property(account => account.UpdatedAt).IsRequired();
        builder.Property(account => account.Version).HasColumnName("xmin").IsRowVersion();
        builder.Ignore(account => account.IsActive);

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(account => account.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(account => account.AccountNumber).IsUnique();
        builder.HasIndex(account => account.CustomerId);
    }
}
