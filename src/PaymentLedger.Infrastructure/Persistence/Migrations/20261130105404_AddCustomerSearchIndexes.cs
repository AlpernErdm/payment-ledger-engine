using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaymentLedger.Infrastructure.Persistence.Migrations
{
    public partial class AddCustomerSearchIndexes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.Sql("""
                CREATE INDEX ix_customers_full_name_trgm
                    ON customers USING gin ((first_name || ' ' || last_name) gin_trgm_ops);

                CREATE INDEX ix_customers_email_trgm
                    ON customers USING gin (email gin_trgm_ops);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS ix_customers_email_trgm;
                DROP INDEX IF EXISTS ix_customers_full_name_trgm;
                """);

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");
        }
    }
}
