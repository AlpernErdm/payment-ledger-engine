namespace PaymentLedger.Domain.Transactions;

public sealed class LedgerEntry
{
    private LedgerEntry()
    {
    }

    private LedgerEntry(
        Guid transactionId,
        Guid accountId,
        EntryDirection direction,
        decimal amount,
        decimal balanceAfter,
        DateTimeOffset createdAt)
    {
        TransactionId = transactionId;
        AccountId = accountId;
        Direction = direction;
        Amount = amount;
        BalanceAfter = balanceAfter;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public Guid TransactionId { get; private set; }

    public Guid AccountId { get; private set; }

    public EntryDirection Direction { get; private set; }

    public decimal Amount { get; private set; }

    public decimal BalanceAfter { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    internal static LedgerEntry Debit(Guid transactionId, Guid accountId, decimal amount, decimal balanceAfter, DateTimeOffset now) =>
        new(transactionId, accountId, EntryDirection.Debit, amount, balanceAfter, now);

    internal static LedgerEntry Credit(Guid transactionId, Guid accountId, decimal amount, decimal balanceAfter, DateTimeOffset now) =>
        new(transactionId, accountId, EntryDirection.Credit, amount, balanceAfter, now);
}
