using System.Globalization;
using PaymentLedger.Application.Abstractions.Identifiers;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Transactions;
using PaymentLedger.UnitTests.Domain;

namespace PaymentLedger.UnitTests.Application.Fakes;

internal sealed class InMemoryLedger : IAccountRepository, ITransactionRepository, IUnitOfWork, ITransactionReferenceGenerator
{
    private readonly Dictionary<Guid, Account> _accounts = [];
    private readonly List<Transaction> _committed = [];
    private readonly List<Transaction> _staged = [];
    private int _referenceSequence;

    public IReadOnlyList<Transaction> Committed => _committed;

    public List<Guid[]> LockedAccountSets { get; } = [];

    public int SaveCount { get; private set; }

    public Action? BeforeNextSave { get; set; }

    public Account AddAccount(decimal balance = 0m, Currency currency = Currency.TRY)
    {
        var account = DomainTestData.ActiveAccount(balance, currency);
        _accounts[account.Id] = account;
        return account;
    }

    public void Commit(Transaction transaction) => _committed.Add(transaction);

    public Task<bool> ExistsAsync(Guid accountId, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.ContainsKey(accountId));

    public Task<bool> IsOwnedByAsync(Guid accountId, Guid customerId, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.TryGetValue(accountId, out var account) && account.CustomerId == customerId);

    public Task<Guid?> FindIdByNumberAsync(string accountNumber, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.Values.FirstOrDefault(account => account.AccountNumber == accountNumber)?.Id);

    public Task<IReadOnlyDictionary<Guid, Account>> LockForUpdateAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken)
    {
        LockedAccountSets.Add([.. accountIds]);
        IReadOnlyDictionary<Guid, Account> locked = accountIds
            .Where(_accounts.ContainsKey)
            .ToDictionary(id => id, id => _accounts[id]);
        return Task.FromResult(locked);
    }

    public void Add(Account account) => _accounts[account.Id] = account;

    public Task<Transaction?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        Task.FromResult(_committed.SingleOrDefault(transaction => transaction.IdempotencyKey == idempotencyKey));

    public void Add(Transaction transaction) => _staged.Add(transaction);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        var hook = BeforeNextSave;
        BeforeNextSave = null;
        hook?.Invoke();

        _committed.AddRange(_staged);
        _staged.Clear();
        SaveCount++;
        return Task.CompletedTask;
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        try
        {
            return await operation(cancellationToken);
        }
        finally
        {
            _staged.Clear();
        }
    }

    public string Generate(DateTimeOffset timestamp) =>
        $"TX-UNIT-{(++_referenceSequence).ToString(CultureInfo.InvariantCulture)}";
}
