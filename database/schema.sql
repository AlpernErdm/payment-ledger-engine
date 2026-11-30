CREATE TABLE IF NOT EXISTS __ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE TABLE customers (
        id uuid NOT NULL,
        first_name character varying(100) NOT NULL,
        last_name character varying(100) NOT NULL,
        email character varying(254) NOT NULL,
        phone_number character varying(16) NOT NULL,
        national_id character(11) NOT NULL,
        created_at timestamp with time zone NOT NULL,
        updated_at timestamp with time zone NOT NULL,
        CONSTRAINT pk_customers PRIMARY KEY (id),
        CONSTRAINT ck_customers_email_lowercase CHECK (email = lower(email)),
        CONSTRAINT ck_customers_national_id_format CHECK (national_id ~ '^[1-9][0-9]{10}$')
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE TABLE accounts (
        id uuid NOT NULL,
        customer_id uuid NOT NULL,
        account_number character varying(20) NOT NULL,
        currency character varying(3) NOT NULL,
        balance numeric(19,4) NOT NULL,
        status character varying(16) NOT NULL,
        created_at timestamp with time zone NOT NULL,
        updated_at timestamp with time zone NOT NULL,
        CONSTRAINT pk_accounts PRIMARY KEY (id),
        CONSTRAINT ck_accounts_balance_non_negative CHECK (balance >= 0),
        CONSTRAINT ck_accounts_currency CHECK (currency IN ('TRY', 'USD', 'EUR', 'GBP')),
        CONSTRAINT ck_accounts_status CHECK (status IN ('Active', 'Inactive')),
        CONSTRAINT fk_accounts_customers_customer_id FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE TABLE transactions (
        id uuid NOT NULL,
        reference_number character varying(32) NOT NULL,
        type character varying(16) NOT NULL,
        status character varying(16) NOT NULL,
        amount numeric(19,4) NOT NULL,
        currency character varying(3) NOT NULL,
        source_account_id uuid,
        destination_account_id uuid,
        description character varying(250),
        failure_code character varying(64),
        failure_reason character varying(500),
        idempotency_key character varying(64),
        created_at timestamp with time zone NOT NULL,
        processed_at timestamp with time zone,
        CONSTRAINT pk_transactions PRIMARY KEY (id),
        CONSTRAINT ck_transactions_accounts_match_type CHECK ((type = 'Deposit' AND source_account_id IS NULL AND destination_account_id IS NOT NULL)
    OR (type = 'Withdrawal' AND source_account_id IS NOT NULL AND destination_account_id IS NULL)
    OR (type = 'Transfer' AND source_account_id IS NOT NULL AND destination_account_id IS NOT NULL
        AND source_account_id <> destination_account_id)),
        CONSTRAINT ck_transactions_amount_positive CHECK (amount > 0),
        CONSTRAINT ck_transactions_currency CHECK (currency IN ('TRY', 'USD', 'EUR', 'GBP')),
        CONSTRAINT ck_transactions_failure_code_only_when_failed CHECK ((status = 'Failed') = (failure_code IS NOT NULL)),
        CONSTRAINT ck_transactions_status CHECK (status IN ('Pending', 'Completed', 'Failed')),
        CONSTRAINT ck_transactions_type CHECK (type IN ('Deposit', 'Withdrawal', 'Transfer')),
        CONSTRAINT fk_transactions_accounts_destination_account_id FOREIGN KEY (destination_account_id) REFERENCES accounts (id) ON DELETE RESTRICT,
        CONSTRAINT fk_transactions_accounts_source_account_id FOREIGN KEY (source_account_id) REFERENCES accounts (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE TABLE ledger_entries (
        id bigint GENERATED ALWAYS AS IDENTITY,
        transaction_id uuid NOT NULL,
        account_id uuid NOT NULL,
        direction character varying(16) NOT NULL,
        amount numeric(19,4) NOT NULL,
        balance_after numeric(19,4) NOT NULL,
        created_at timestamp with time zone NOT NULL,
        CONSTRAINT pk_ledger_entries PRIMARY KEY (id),
        CONSTRAINT ck_ledger_entries_amount_positive CHECK (amount > 0),
        CONSTRAINT ck_ledger_entries_balance_after_non_negative CHECK (balance_after >= 0),
        CONSTRAINT ck_ledger_entries_direction CHECK (direction IN ('Debit', 'Credit')),
        CONSTRAINT fk_ledger_entries_accounts_account_id FOREIGN KEY (account_id) REFERENCES accounts (id) ON DELETE RESTRICT,
        CONSTRAINT fk_ledger_entries_transactions_transaction_id FOREIGN KEY (transaction_id) REFERENCES transactions (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE UNIQUE INDEX ix_accounts_account_number ON accounts (account_number);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE INDEX ix_accounts_customer_id ON accounts (customer_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE INDEX ix_customers_created_at ON customers (created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE UNIQUE INDEX ix_customers_email ON customers (email);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE UNIQUE INDEX ix_customers_national_id ON customers (national_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE INDEX ix_ledger_entries_account_id_created_at_id ON ledger_entries (account_id, created_at, id) INCLUDE (direction, amount, balance_after);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE INDEX ix_ledger_entries_transaction_id ON ledger_entries (transaction_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE INDEX ix_transactions_created_at ON transactions (created_at) INCLUDE (type, status, currency, amount);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE INDEX ix_transactions_destination_account_id_created_at ON transactions (destination_account_id, created_at DESC) WHERE destination_account_id IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE UNIQUE INDEX ix_transactions_idempotency_key ON transactions (idempotency_key) WHERE idempotency_key IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE UNIQUE INDEX ix_transactions_reference_number ON transactions (reference_number);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    CREATE INDEX ix_transactions_source_account_id_created_at ON transactions (source_account_id, created_at DESC) WHERE source_account_id IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105332_InitialCreate') THEN
    INSERT INTO __ef_migrations_history (migration_id, product_version)
    VALUES ('20261130105332_InitialCreate', '10.0.15');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105404_AddCustomerSearchIndexes') THEN
    CREATE EXTENSION IF NOT EXISTS pg_trgm;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105404_AddCustomerSearchIndexes') THEN
    CREATE INDEX ix_customers_full_name_trgm
        ON customers USING gin ((first_name || ' ' || last_name) gin_trgm_ops);

    CREATE INDEX ix_customers_email_trgm
        ON customers USING gin (email gin_trgm_ops);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105404_AddCustomerSearchIndexes') THEN
    INSERT INTO __ef_migrations_history (migration_id, product_version)
    VALUES ('20261130105404_AddCustomerSearchIndexes', '10.0.15');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105420_AddLedgerImmutabilityGuards') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130105420_AddLedgerImmutabilityGuards') THEN
    INSERT INTO __ef_migrations_history (migration_id, product_version)
    VALUES ('20261130105420_AddLedgerImmutabilityGuards', '10.0.15');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130170639_AddCustomerLogins') THEN
    CREATE TABLE customer_logins (
        customer_id uuid NOT NULL,
        password_hash character varying(256) NOT NULL,
        failed_attempts integer NOT NULL,
        locked_until timestamp with time zone,
        created_at timestamp with time zone NOT NULL,
        last_signed_in_at timestamp with time zone,
        CONSTRAINT pk_customer_logins PRIMARY KEY (customer_id),
        CONSTRAINT ck_customer_logins_failed_attempts_non_negative CHECK (failed_attempts >= 0),
        CONSTRAINT fk_customer_logins_customers_customer_id FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "migration_id" = '20261130170639_AddCustomerLogins') THEN
    INSERT INTO __ef_migrations_history (migration_id, product_version)
    VALUES ('20261130170639_AddCustomerLogins', '10.0.15');
    END IF;
END $EF$;
COMMIT;

