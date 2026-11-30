using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using PaymentLedger.Application.Abstractions.Identifiers;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Abstractions.Security;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Application.CustomerAccess;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Customers;
using PaymentLedger.UnitTests.Domain;

namespace PaymentLedger.UnitTests.Application;

public sealed class CustomerRegistrationServiceTests
{
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly ICustomerLoginRepository _logins = Substitute.For<ICustomerLoginRepository>();
    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CustomerRegistrationService _service;

    public CustomerRegistrationServiceTests()
    {
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash(Arg.Any<string>()).Returns(call => $"hashed:{call.Arg<string>()}");
        var numbers = Substitute.For<IAccountNumberGenerator>();
        numbers.Generate().Returns("4000123412341234");

        _service = new CustomerRegistrationService(
            _customers,
            _logins,
            _accounts,
            _unitOfWork,
            hasher,
            numbers,
            new RegisterCustomerRequestValidator(),
            new FakeTimeProvider(DomainTestData.Now));
    }

    [Fact]
    public async Task Register_CreatesCustomerLoginAndDefaultAccountInOneSave()
    {
        var result = await _service.RegisterAsync(Request(), default);

        var identity = result.Value;
        identity.Email.ShouldBe("deniz.kaya@example.com");
        identity.FullName.ShouldBe("Deniz Kaya");
        _customers.Received(1).Add(Arg.Is<Customer>(customer => customer.Id == identity.CustomerId && customer.NationalId == "10000000146"));
        _logins.Received(1).Add(Arg.Is<CustomerLogin>(login => login.CustomerId == identity.CustomerId && login.PasswordHash == "hashed:Str0ngPassword"));
        _accounts.Received(1).Add(Arg.Is<Account>(account => account.CustomerId == identity.CustomerId && account.Currency == Currency.TRY));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_WithExistingNationalId_ReturnsConflictWithoutCreatingAnything()
    {
        _customers.IsNationalIdTakenAsync(Arg.Is("10000000146"), Arg.Any<CancellationToken>()).Returns(true);

        var result = await _service.RegisterAsync(Request(), default);

        result.Error.Code.ShouldBe("CUSTOMER_NATIONAL_ID_EXISTS");
        _customers.DidNotReceive().Add(Arg.Any<Customer>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_WithInvalidData_ReturnsFieldErrors()
    {
        var result = await _service.RegisterAsync(Request() with { NationalId = "12345678901", Password = "weak", PhoneNumber = "0532" }, default);

        result.Error.ShouldBeOfType<ValidationError>().Failures.Keys.ShouldBe(["nationalId", "password", "phoneNumber"], ignoreOrder: true);
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    private static RegisterCustomerRequest Request() =>
        new("Deniz", "Kaya", "Deniz.Kaya@Example.com", "+905321112233", "10000000146", "Str0ngPassword");
}
