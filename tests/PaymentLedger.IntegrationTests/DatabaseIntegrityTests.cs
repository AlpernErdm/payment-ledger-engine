using Npgsql;
using PaymentLedger.IntegrationTests.Infrastructure;

namespace PaymentLedger.IntegrationTests;

[Collection(LedgerApiCollection.Name)]
public sealed class DatabaseIntegrityTests(LedgerApiFactory factory)
{
    [Fact]
    public async Task LedgerEntries_CannotBeUpdatedOrDeleted()
    {
        var transactionId = await CreateCompletedDepositAsync();

        var update = await ExecuteExpectingFailureAsync("UPDATE ledger_entries SET amount = 1 WHERE transaction_id = @id", transactionId);
        var delete = await ExecuteExpectingFailureAsync("DELETE FROM ledger_entries WHERE transaction_id = @id", transactionId);

        update.SqlState.ShouldBe(PostgresErrorCodes.IntegrityConstraintViolation);
        delete.SqlState.ShouldBe(PostgresErrorCodes.IntegrityConstraintViolation);
    }

    [Fact]
    public async Task FinalizedTransactions_CannotBeRewrittenOrDeleted()
    {
        var transactionId = await CreateCompletedDepositAsync();

        var rewrite = await ExecuteExpectingFailureAsync("UPDATE transactions SET amount = amount + 1 WHERE id = @id", transactionId);
        var delete = await ExecuteExpectingFailureAsync("DELETE FROM transactions WHERE id = @id", transactionId);

        rewrite.SqlState.ShouldBe(PostgresErrorCodes.IntegrityConstraintViolation);
        delete.SqlState.ShouldBe(PostgresErrorCodes.IntegrityConstraintViolation);
    }

    [Fact]
    public async Task History_CannotBeTruncated()
    {
        await CreateCompletedDepositAsync();

        var failure = await ExecuteExpectingFailureAsync("TRUNCATE ledger_entries, transactions CASCADE", Guid.Empty);

        failure.SqlState.ShouldBe(PostgresErrorCodes.IntegrityConstraintViolation);
    }

    [Fact]
    public async Task AccountBalance_CannotBecomeNegativeEvenWithDirectSql()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 10m);

        var failure = await ExecuteExpectingFailureAsync("UPDATE accounts SET balance = balance - 11 WHERE id = @id", account.Id);

        failure.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        failure.ConstraintName.ShouldBe("ck_accounts_balance_non_negative");
    }

    [Fact]
    public async Task Transactions_MustReferenceAccountsMatchingTheirType()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync();

        var failure = await ExecuteExpectingFailureAsync(
            """
            INSERT INTO transactions (id, reference_number, type, status, amount, currency, source_account_id, created_at)
            VALUES (gen_random_uuid(), 'TX-INVALID', 'Deposit', 'Completed', 10, 'TRY', @id, now())
            """,
            account.Id);

        failure.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        failure.ConstraintName.ShouldBe("ck_transactions_accounts_match_type");
    }

    private async Task<Guid> CreateCompletedDepositAsync()
    {
        var client = await factory.CreateLedgerClientAsync();
        var account = await client.CreateAccountAsync();
        var transaction = await LedgerClient.ReadTransactionAsync(await client.DepositAsync(account.Id, 10m));
        return transaction.Id;
    }

    private async Task<PostgresException> ExecuteExpectingFailureAsync(string sql, Guid id)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);

        return await Should.ThrowAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
    }
}
