namespace PaymentLedger.Application.Abstractions.Security;

public interface ICurrentUser
{
    Guid? CustomerId { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}
