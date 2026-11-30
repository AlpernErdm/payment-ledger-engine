using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;

namespace PaymentLedger.Application.Transactions;

internal abstract record MoneyMovement(decimal Amount, string? Description)
{
    public abstract TransactionType Type { get; }

    public abstract Guid? SourceAccountId { get; }

    public abstract Guid? DestinationAccountId { get; }

    public IReadOnlyCollection<Guid> AccountIds =>
        new[] { SourceAccountId, DestinationAccountId }.OfType<Guid>().Distinct().ToArray();

    public abstract Transaction Execute(
        IReadOnlyDictionary<Guid, Account> lockedAccounts,
        TransactionMetadata metadata,
        DateTimeOffset now);

    public bool Describes(Transaction transaction) =>
        transaction.Type == Type
        && transaction.SourceAccountId == SourceAccountId
        && transaction.DestinationAccountId == DestinationAccountId
        && transaction.Amount == Amount;
}

internal sealed record DepositMovement(Guid AccountId, decimal Amount, string? Description)
    : MoneyMovement(Amount, Description)
{
    public override TransactionType Type => TransactionType.Deposit;

    public override Guid? SourceAccountId => null;

    public override Guid? DestinationAccountId => AccountId;

    public override Transaction Execute(
        IReadOnlyDictionary<Guid, Account> lockedAccounts,
        TransactionMetadata metadata,
        DateTimeOffset now) =>
        Transaction.Deposit(lockedAccounts[AccountId], Amount, metadata, now);
}

internal sealed record WithdrawalMovement(Guid AccountId, decimal Amount, string? Description)
    : MoneyMovement(Amount, Description)
{
    public override TransactionType Type => TransactionType.Withdrawal;

    public override Guid? SourceAccountId => AccountId;

    public override Guid? DestinationAccountId => null;

    public override Transaction Execute(
        IReadOnlyDictionary<Guid, Account> lockedAccounts,
        TransactionMetadata metadata,
        DateTimeOffset now) =>
        Transaction.Withdraw(lockedAccounts[AccountId], Amount, metadata, now);
}

internal sealed record TransferMovement(Guid FromAccountId, Guid ToAccountId, decimal Amount, string? Description)
    : MoneyMovement(Amount, Description)
{
    public override TransactionType Type => TransactionType.Transfer;

    public override Guid? SourceAccountId => FromAccountId;

    public override Guid? DestinationAccountId => ToAccountId;

    public override Transaction Execute(
        IReadOnlyDictionary<Guid, Account> lockedAccounts,
        TransactionMetadata metadata,
        DateTimeOffset now) =>
        Transaction.Transfer(lockedAccounts[FromAccountId], lockedAccounts[ToAccountId], Amount, metadata, now);
}
