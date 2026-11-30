using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Infrastructure.Persistence.Configurations;

internal sealed class CustomerLoginConfiguration : IEntityTypeConfiguration<CustomerLogin>
{
    public void Configure(EntityTypeBuilder<CustomerLogin> builder)
    {
        builder.ToTable("customer_logins", table =>
            table.HasCheckConstraint("ck_customer_logins_failed_attempts_non_negative", "failed_attempts >= 0"));

        builder.HasKey(login => login.CustomerId);
        builder.Property(login => login.CustomerId).ValueGeneratedNever();
        builder.Property(login => login.PasswordHash).HasMaxLength(256).IsRequired();
        builder.Property(login => login.FailedAttempts).IsRequired();
        builder.Property(login => login.CreatedAt).IsRequired();
        builder.Property(login => login.Version).HasColumnName("xmin").IsRowVersion();

        builder.HasOne<Customer>()
            .WithOne()
            .HasForeignKey<CustomerLogin>(login => login.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
