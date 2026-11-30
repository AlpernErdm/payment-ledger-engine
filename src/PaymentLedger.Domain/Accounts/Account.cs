using PaymentLedger.Domain.Common;

namespace PaymentLedger.Domain.Accounts;

public sealed class Account
{
    private Account()
    {
        AccountNumber = string.Empty;
    }

    private Account(Guid id, Guid customerId, string accountNumber, Currency currency, DateTimeOffset now)
    {
        Id = id;
        CustomerId = customerId;
        AccountNumber = accountNumber;
        Currency = currency;
        Balance = 0m;
        Status = AccountStatus.Active;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public string AccountNumber { get; private set; }

    public Currency Currency { get; private set; }

    public decimal Balance { get; private set; }

    public AccountStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public uint Version { get; private set; }

    public bool IsActive => Status == AccountStatus.Active;

    public static Account Open(Guid customerId, string accountNumber, Currency currency, DateTimeOffset now)
    {
        if (customerId == Guid.Empty)
        {
            throw new ArgumentException("Customer id is required.", nameof(customerId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(accountNumber);

        if (!Enum.IsDefined(currency))
        {
            throw new ArgumentOutOfRangeException(nameof(currency), currency, "Unsupported currency.");
        }

        return new Account(Guid.CreateVersion7(now), customerId, accountNumber, currency, now);
    }

    public void ChangeStatus(AccountStatus status, DateTimeOffset now)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown account status.");
        }

        if (Status == status)
        {
            return;
        }

        Status = status;
        UpdatedAt = now;
    }

    public Result CanDebit(decimal amount, Currency currency)
    {
        var acceptance = CanAccept(currency);
        if (acceptance.IsFailure)
        {
            return acceptance;
        }

        return Balance >= amount ? Result.Success() : AccountErrors.InsufficientFunds(Id);
    }

    public Result CanCredit(Currency currency) => CanAccept(currency);

    internal decimal Debit(decimal amount, DateTimeOffset now)
    {
        MoneyRules.EnsureValidTransactionAmount(amount, nameof(amount));
        ThrowIfFailed(CanDebit(amount, Currency));

        Balance -= amount;
        UpdatedAt = now;
        return Balance;
    }

    internal decimal Credit(decimal amount, DateTimeOffset now)
    {
        MoneyRules.EnsureValidTransactionAmount(amount, nameof(amount));
        ThrowIfFailed(CanCredit(Currency));

        Balance += amount;
        UpdatedAt = now;
        return Balance;
    }

    private Result CanAccept(Currency currency)
    {
        if (!IsActive)
        {
            return AccountErrors.Inactive(Id);
        }

        return Currency == currency ? Result.Success() : AccountErrors.CurrencyMismatch(Id, Currency, currency);
    }

    private static void ThrowIfFailed(Result result)
    {
        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.Error.Message);
        }
    }
}
