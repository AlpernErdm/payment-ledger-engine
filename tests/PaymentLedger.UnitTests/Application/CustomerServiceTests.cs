using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Application.Customers;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Customers;
using PaymentLedger.UnitTests.Application.Fakes;
using PaymentLedger.UnitTests.Domain;

namespace PaymentLedger.UnitTests.Application;

public sealed class CustomerServiceTests
{
    private const string ValidNationalId = "10000000146";

    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CustomerService _service;

    public CustomerServiceTests()
    {
        _service = new CustomerService(
            _customers,
            Substitute.For<ICustomerQueries>(),
            _unitOfWork,
            new CreateCustomerRequestValidator(),
            new UpdateCustomerRequestValidator(),
            new CustomerSearchQueryValidator(),
            new AccessGuard(FakeCurrentUser.Staff(), Substitute.For<IAccountRepository>()),
            new FakeTimeProvider(DomainTestData.Now));
    }

    [Fact]
    public async Task Create_WithValidRequest_NormalizesAndPersistsCustomer()
    {
        var request = new CreateCustomerRequest("Ayşe", "Yılmaz", "Ayse@Example.com", "+905321112233", ValidNationalId);

        var result = await _service.CreateAsync(request, default);

        result.Value.Email.ShouldBe("ayse@example.com");
        result.Value.MaskedNationalId.ShouldBe("10*******46");
        _customers.Received(1).Add(Arg.Is<Customer>(customer => customer.Email == "ayse@example.com"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WithTakenEmail_ReturnsConflict()
    {
        _customers.IsEmailTakenAsync(Arg.Is("ayse@example.com"), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(true);
        var request = new CreateCustomerRequest("Ayşe", "Yılmaz", "AYSE@example.com", "+905321112233", ValidNationalId);

        var result = await _service.CreateAsync(request, default);

        result.Error.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Code.ShouldBe("CUSTOMER_EMAIL_EXISTS");
        _customers.DidNotReceive().Add(Arg.Any<Customer>());
    }

    [Fact]
    public async Task Create_WithInvalidInput_ReturnsFieldLevelErrors()
    {
        var request = new CreateCustomerRequest("", "Yılmaz", "not-an-email", "05321112233", "12345678901");

        var result = await _service.CreateAsync(request, default);

        var failures = result.Error.ShouldBeOfType<ValidationError>().Failures;
        failures.Keys.ShouldBe(["firstName", "email", "phoneNumber", "nationalId"], ignoreOrder: true);
        failures["firstName"].ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Update_WithStaleVersion_ReturnsPreconditionFailed()
    {
        var customer = Customer.Create("Ali", "Kaya", "ali@example.com", "+905321112233", ValidNationalId, DomainTestData.Now);
        _customers.GetByIdAsync(Arg.Is(customer.Id), Arg.Any<CancellationToken>()).Returns(customer);
        var request = new UpdateCustomerRequest("Ali", "Kaya", "ali@example.com", "+905321112233");

        var result = await _service.UpdateAsync(customer.Id, request, expectedVersion: 42, default);

        result.Error.Type.ShouldBe(ErrorType.PreconditionFailed);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_UnknownCustomer_ReturnsNotFound()
    {
        var request = new UpdateCustomerRequest("Ali", "Kaya", "ali@example.com", "+905321112233");

        var result = await _service.UpdateAsync(Guid.NewGuid(), request, expectedVersion: null, default);

        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }
}
