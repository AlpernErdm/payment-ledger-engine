namespace PaymentLedger.Domain.Customers;

public sealed class CustomerLogin
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private CustomerLogin()
    {
        PasswordHash = string.Empty;
    }

    private CustomerLogin(Guid customerId, string passwordHash, DateTimeOffset now)
    {
        CustomerId = customerId;
        PasswordHash = passwordHash;
        CreatedAt = now;
    }

    public Guid CustomerId { get; private set; }

    public string PasswordHash { get; private set; }

    public int FailedAttempts { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? LastSignedInAt { get; private set; }

    public uint Version { get; private set; }

    public static CustomerLogin Create(Guid customerId, string passwordHash, DateTimeOffset now)
    {
        if (customerId == Guid.Empty)
        {
            throw new ArgumentException("Customer id is required.", nameof(customerId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        return new CustomerLogin(customerId, passwordHash, now);
    }

    public bool IsLockedOut(DateTimeOffset now) => LockedUntil > now;

    public void RecordFailedAttempt(DateTimeOffset now)
    {
        FailedAttempts++;
        if (FailedAttempts >= MaxFailedAttempts)
        {
            LockedUntil = now + LockoutDuration;
            FailedAttempts = 0;
        }
    }

    public void RecordSuccessfulSignIn(DateTimeOffset now)
    {
        FailedAttempts = 0;
        LockedUntil = null;
        LastSignedInAt = now;
    }

    public void ReplacePasswordHash(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        PasswordHash = passwordHash;
    }
}
