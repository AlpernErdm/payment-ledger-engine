using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Infrastructure.Persistence.Configurations;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    private const string AccountsMatchType = """
        (type = 'Deposit' AND source_account_id IS NULL AND destination_account_id IS NOT NULL)
        OR (type = 'Withdrawal' AND source_account_id IS NOT NULL AND destination_account_id IS NULL)
        OR (type = 'Transfer' AND source_account_id IS NOT NULL AND destination_account_id IS NOT NULL
            AND source_account_id <> destination_account_id)
        """;

    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions", table =>
        {
            table.HasCheckConstraint("ck_transactions_amount_positive", "amount > 0");
            table.HasCheckConstraint("ck_transactions_type", CheckConstraints.AllowedValues<TransactionType>("type"));
            table.HasCheckConstraint("ck_transactions_status", CheckConstraints.AllowedValues<TransactionStatus>("status"));
            table.HasCheckConstraint("ck_transactions_currency", CheckConstraints.AllowedValues<Currency>("currency"));
            table.HasCheckConstraint("ck_transactions_accounts_match_type", AccountsMatchType);
            table.HasCheckConstraint(
                "ck_transactions_failure_code_only_when_failed",
                "(status = 'Failed') = (failure_code IS NOT NULL)");
        });

        builder.HasKey(transaction => transaction.Id);
        builder.Property(transaction => transaction.Id).ValueGeneratedNever();

        builder.Property(transaction => transaction.ReferenceNumber).HasMaxLength(32).IsRequired();
        builder.Property(transaction => transaction.Amount).IsRequired();
        builder.Property(transaction => transaction.Description).HasMaxLength(250);
        builder.Property(transaction => transaction.FailureCode).HasMaxLength(64);
        builder.Property(transaction => transaction.FailureReason).HasMaxLength(500);
        builder.Property(transaction => transaction.IdempotencyKey).HasMaxLength(64);
        builder.Property(transaction => transaction.CreatedAt).IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(transaction => transaction.SourceAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(transaction => transaction.DestinationAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(transaction => transaction.LedgerEntries)
            .WithOne()
            .HasForeignKey(entry => entry.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(transaction => transaction.LedgerEntries).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(transaction => transaction.ReferenceNumber).IsUnique();

        builder.HasIndex(transaction => transaction.IdempotencyKey)
            .IsUnique()
            .HasFilter("idempotency_key IS NOT NULL");

        builder.HasIndex(transaction => new { transaction.SourceAccountId, transaction.CreatedAt })
            .IsDescending(false, true)
            .HasFilter("source_account_id IS NOT NULL");

        builder.HasIndex(transaction => new { transaction.DestinationAccountId, transaction.CreatedAt })
            .IsDescending(false, true)
            .HasFilter("destination_account_id IS NOT NULL");

        builder.HasIndex(transaction => transaction.CreatedAt)
            .IncludeProperties(transaction => new
            {
                transaction.Type,
                transaction.Status,
                transaction.Currency,
                transaction.Amount,
            });
    }
}
