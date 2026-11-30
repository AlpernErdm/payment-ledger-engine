using PaymentLedger.Domain.Customers;
using static PaymentLedger.UnitTests.Domain.DomainTestData;

namespace PaymentLedger.UnitTests.Domain;

public sealed class CustomerTests
{
    [Fact]
    public void Create_NormalizesEmailAndTrimsFields()
    {
        var customer = Customer.Create("  Ayşe ", " Yılmaz ", "  Ayse.Yilmaz@Example.COM ", " +905321112233 ", " 10000000146 ", Now);

        customer.FirstName.ShouldBe("Ayşe");
        customer.LastName.ShouldBe("Yılmaz");
        customer.Email.ShouldBe("ayse.yilmaz@example.com");
        customer.PhoneNumber.ShouldBe("+905321112233");
        customer.NationalId.ShouldBe("10000000146");
        customer.CreatedAt.ShouldBe(Now);
        customer.UpdatedAt.ShouldBe(Now);
    }

    [Fact]
    public void UpdateProfile_ChangesContactDataButKeepsNationalId()
    {
        var customer = Customer.Create("Ali", "Kaya", "ali@example.com", "+905321112233", "10000000146", Now);
        var later = Now.AddDays(1);

        customer.UpdateProfile("Ali Can", "Kaya", "ALI.CAN@example.com", "+905559998877", later);

        customer.FirstName.ShouldBe("Ali Can");
        customer.Email.ShouldBe("ali.can@example.com");
        customer.PhoneNumber.ShouldBe("+905559998877");
        customer.NationalId.ShouldBe("10000000146");
        customer.UpdatedAt.ShouldBe(later);
        customer.CreatedAt.ShouldBe(Now);
    }

    [Theory]
    [InlineData("", "Kaya")]
    [InlineData("Ali", " ")]
    public void Create_WithBlankName_Throws(string firstName, string lastName)
    {
        Should.Throw<ArgumentException>(
            () => Customer.Create(firstName, lastName, "ali@example.com", "+905321112233", "10000000146", Now));
    }
}
