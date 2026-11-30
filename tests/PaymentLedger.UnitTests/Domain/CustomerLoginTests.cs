using PaymentLedger.Domain.Customers;
using static PaymentLedger.UnitTests.Domain.DomainTestData;

namespace PaymentLedger.UnitTests.Domain;

public sealed class CustomerLoginTests
{
    [Fact]
    public void RepeatedFailures_LockSigningInForTheLockoutDuration()
    {
        var login = CustomerLogin.Create(Guid.NewGuid(), "hash", Now);

        for (var attempt = 1; attempt < CustomerLogin.MaxFailedAttempts; attempt++)
        {
            login.RecordFailedAttempt(Now);
            login.IsLockedOut(Now).ShouldBeFalse();
        }

        login.RecordFailedAttempt(Now);

        login.IsLockedOut(Now).ShouldBeTrue();
        login.LockedUntil.ShouldBe(Now + CustomerLogin.LockoutDuration);
        login.IsLockedOut(Now + CustomerLogin.LockoutDuration).ShouldBeFalse();
    }

    [Fact]
    public void SuccessfulSignIn_ResetsFailuresAndRecordsTime()
    {
        var login = CustomerLogin.Create(Guid.NewGuid(), "hash", Now);
        login.RecordFailedAttempt(Now);
        var later = Now.AddMinutes(1);

        login.RecordSuccessfulSignIn(later);

        login.FailedAttempts.ShouldBe(0);
        login.LockedUntil.ShouldBeNull();
        login.LastSignedInAt.ShouldBe(later);
    }
}
