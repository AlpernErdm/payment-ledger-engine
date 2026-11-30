using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Infrastructure.Persistence.Configurations;

internal sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("ledger_entries", table =>
        {
            table.HasCheckConstraint("ck_ledger_entries_amount_positive", "amount > 0");
            table.HasCheckConstraint("ck_ledger_entries_balance_after_non_negative", "balance_after >= 0");
            table.HasCheckConstraint("ck_ledger_entries_direction", CheckConstraints.AllowedValues<EntryDirection>("direction"));
        });

        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).UseIdentityAlwaysColumn();

        builder.Property(entry => entry.Amount).IsRequired();
        builder.Property(entry => entry.BalanceAfter).IsRequired();
        builder.Property(entry => entry.CreatedAt).IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entry => entry.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entry => new { entry.AccountId, entry.CreatedAt, entry.Id })
            .IncludeProperties(entry => new { entry.Direction, entry.Amount, entry.BalanceAfter });
    }
}
