using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Abstractions.Security;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.CustomerAccess;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Customers;
using PaymentLedger.UnitTests.Domain;

namespace PaymentLedger.UnitTests.Application;

public sealed class CustomerAccessServiceTests
{
    private const string Password = "Str0ngPassword";

    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly ICustomerLoginRepository _logins = Substitute.For<ICustomerLoginRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeTimeProvider _clock = new(DomainTestData.Now);
    private readonly Customer _customer = Customer.Create("Ayşe", "Yılmaz", "ayse@example.com", "+905321112233", "10000000146", DomainTestData.Now);
    private readonly CustomerAccessService _service;

    public CustomerAccessServiceTests()
    {
        _customers.FindByNationalIdAsync(Arg.Is("10000000146"), Arg.Any<CancellationToken>()).Returns(_customer);
        _customers.GetByIdAsync(Arg.Is(_customer.Id), Arg.Any<CancellationToken>()).Returns(_customer);
        _service = new CustomerAccessService(
            _customers,
            _logins,
            _unitOfWork,
            new PlainTextHasher(),
            new ActivateDigitalBankingRequestValidator(),
            new CustomerSignInRequestValidator(),
            _clock);
    }

    [Fact]
    public async Task Activate_WithMatchingIdentity_StoresHashedPassword()
    {
        var result = await _service.ActivateAsync(new ActivateDigitalBankingRequest("10000000146", " AYSE@example.com ", Password), default);

        result.IsSuccess.ShouldBeTrue();
        _logins.Received(1).Add(Arg.Is<CustomerLogin>(login => login.CustomerId == _customer.Id && login.PasswordHash == $"hashed:{Password}"));
    }

    [Fact]
    public async Task Activate_WithWrongEmail_IsRejectedWithoutRevealingWhichFieldFailed()
    {
        var result = await _service.ActivateAsync(new ActivateDigitalBankingRequest("10000000146", "other@example.com", Password), default);

        result.Error.ShouldBe(CustomerAccessErrors.ActivationRejected);
        _logins.DidNotReceive().Add(Arg.Any<CustomerLogin>());
    }

    [Fact]
    public async Task Activate_Twice_ReturnsConflict()
    {
        _logins.ExistsAsync(Arg.Is(_customer.Id), Arg.Any<CancellationToken>()).Returns(true);

        var result = await _service.ActivateAsync(new ActivateDigitalBankingRequest("10000000146", "ayse@example.com", Password), default);

        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Theory]
    [InlineData("short1A")]
    [InlineData("alllowercase123")]
    [InlineData("NoDigitsInHere")]
    public async Task Activate_WithWeakPassword_ReturnsValidationError(string password)
    {
        var result = await _service.ActivateAsync(new ActivateDigitalBankingRequest("10000000146", "ayse@example.com", password), default);

        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task SignIn_WithCorrectPassword_ReturnsIdentity()
    {
        var login = ExistingLogin();

        var result = await _service.SignInAsync(new CustomerSignInRequest("Ayse@Example.com", Password), default);

        result.Value.ShouldBe(new CustomerIdentity(_customer.Id, "ayse@example.com", "Ayşe Yılmaz"));
        login.LastSignedInAt.ShouldBe(DomainTestData.Now);
    }

    [Fact]
    public async Task SignIn_WithUnknownEmail_ReturnsInvalidCredentials()
    {
        var result = await _service.SignInAsync(new CustomerSignInRequest("nobody@example.com", Password), default);

        result.Error.ShouldBe(CustomerAccessErrors.InvalidCredentials);
    }

    [Fact]
    public async Task SignIn_LocksAfterRepeatedWrongPasswords()
    {
        var login = ExistingLogin();
        Result<CustomerIdentity> last = CustomerAccessErrors.InvalidCredentials;

        for (var attempt = 0; attempt < CustomerLogin.MaxFailedAttempts; attempt++)
        {
            last = await _service.SignInAsync(new CustomerSignInRequest("ayse@example.com", "Wrong-password1"), default);
        }

        last.Error.Code.ShouldBe("SIGN_IN_LOCKED");
        login.IsLockedOut(DomainTestData.Now).ShouldBeTrue();

        var correctButLocked = await _service.SignInAsync(new CustomerSignInRequest("ayse@example.com", Password), default);
        correctButLocked.Error.Code.ShouldBe("SIGN_IN_LOCKED");
    }

    private CustomerLogin ExistingLogin()
    {
        var login = CustomerLogin.Create(_customer.Id, $"hashed:{Password}", DomainTestData.Now);
        _logins.FindByEmailAsync(Arg.Is("ayse@example.com"), Arg.Any<CancellationToken>()).Returns(login);
        return login;
    }

    private sealed class PlainTextHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hashed:{password}";

        public bool Verify(string passwordHash, string password) => passwordHash == Hash(password);
    }
}

public sealed class NameMaskingTests
{
    [Theory]
    [InlineData("Ayşe", "Yılmaz", "Ay** Yı****")]
    [InlineData("Ali Can", "Öz", "Al* Ca* Ö*")]
    public void Mask_KeepsOnlyLeadingCharacters(string firstName, string lastName, string expected)
    {
        NameMasking.Mask(firstName, lastName).ShouldBe(expected);
    }
}
