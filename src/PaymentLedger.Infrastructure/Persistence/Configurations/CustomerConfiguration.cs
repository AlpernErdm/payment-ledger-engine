using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers", table =>
        {
            table.HasCheckConstraint("ck_customers_email_lowercase", "email = lower(email)");
            table.HasCheckConstraint("ck_customers_national_id_format", "national_id ~ '^[1-9][0-9]{10}$'");
        });

        builder.HasKey(customer => customer.Id);
        builder.Property(customer => customer.Id).ValueGeneratedNever();

        builder.Property(customer => customer.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(customer => customer.LastName).HasMaxLength(100).IsRequired();
        builder.Property(customer => customer.Email).HasMaxLength(254).IsRequired();
        builder.Property(customer => customer.PhoneNumber).HasMaxLength(16).IsRequired();
        builder.Property(customer => customer.NationalId).HasMaxLength(11).IsFixedLength().IsRequired();
        builder.Property(customer => customer.CreatedAt).IsRequired();
        builder.Property(customer => customer.UpdatedAt).IsRequired();
        builder.Property(customer => customer.Version).HasColumnName("xmin").IsRowVersion();

        builder.HasIndex(customer => customer.Email).IsUnique();
        builder.HasIndex(customer => customer.NationalId).IsUnique();
        builder.HasIndex(customer => customer.CreatedAt);
    }
}
