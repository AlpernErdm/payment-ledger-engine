using PaymentLedger.Application.Abstractions.Security;

namespace PaymentLedger.UnitTests.Application.Fakes;

internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? CustomerId { get; set; }

    public static FakeCurrentUser Staff() => new();

    public static FakeCurrentUser Customer(Guid customerId) => new() { CustomerId = customerId };
}
