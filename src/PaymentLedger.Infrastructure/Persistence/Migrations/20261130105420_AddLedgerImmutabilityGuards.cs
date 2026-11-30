using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaymentLedger.Infrastructure.Persistence.Migrations
{
    public partial class AddLedgerImmutabilityGuards : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE FUNCTION reject_ledger_entry_modification() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'ledger_entries is append-only: % is not allowed', TG_OP
                        USING ERRCODE = 'integrity_constraint_violation';
                END;
                $$;

                CREATE TRIGGER trg_ledger_entries_append_only
                    BEFORE UPDATE OR DELETE ON ledger_entries
                    FOR EACH ROW EXECUTE FUNCTION reject_ledger_entry_modification();

                CREATE TRIGGER trg_ledger_entries_no_truncate
                    BEFORE TRUNCATE ON ledger_entries
                    FOR EACH STATEMENT EXECUTE FUNCTION reject_ledger_entry_modification();

                CREATE FUNCTION guard_transaction_history() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    IF TG_OP IN ('DELETE', 'TRUNCATE') THEN
                        RAISE EXCEPTION 'transaction history cannot be deleted'
                            USING ERRCODE = 'integrity_constraint_violation';
                    END IF;

                    IF OLD.status <> 'Pending' THEN
                        RAISE EXCEPTION 'transaction % is final and cannot be modified', OLD.reference_number
                            USING ERRCODE = 'integrity_constraint_violation';
                    END IF;

                    IF NEW.id <> OLD.id
                       OR NEW.reference_number <> OLD.reference_number
                       OR NEW.type <> OLD.type
                       OR NEW.amount <> OLD.amount
                       OR NEW.currency <> OLD.currency
                       OR NEW.source_account_id IS DISTINCT FROM OLD.source_account_id
                       OR NEW.destination_account_id IS DISTINCT FROM OLD.destination_account_id
                       OR NEW.created_at <> OLD.created_at THEN
                        RAISE EXCEPTION 'only the outcome of a pending transaction can change'
                            USING ERRCODE = 'integrity_constraint_violation';
                    END IF;

                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER trg_transactions_guard_history
                    BEFORE UPDATE OR DELETE ON transactions
                    FOR EACH ROW EXECUTE FUNCTION guard_transaction_history();

                CREATE TRIGGER trg_transactions_no_truncate
                    BEFORE TRUNCATE ON transactions
                    FOR EACH STATEMENT EXECUTE FUNCTION guard_transaction_history();
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_transactions_no_truncate ON transactions;
                DROP TRIGGER IF EXISTS trg_transactions_guard_history ON transactions;
                DROP FUNCTION IF EXISTS guard_transaction_history();

                DROP TRIGGER IF EXISTS trg_ledger_entries_no_truncate ON ledger_entries;
                DROP TRIGGER IF EXISTS trg_ledger_entries_append_only ON ledger_entries;
                DROP FUNCTION IF EXISTS reject_ledger_entry_modification();
                """);
        }
    }
}
