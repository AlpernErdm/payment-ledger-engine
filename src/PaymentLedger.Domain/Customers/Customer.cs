namespace PaymentLedger.Domain.Customers;

public sealed class Customer
{
    private Customer()
    {
        FirstName = LastName = Email = PhoneNumber = NationalId = string.Empty;
    }

    private Customer(Guid id, string nationalId, DateTimeOffset now)
        : this()
    {
        Id = id;
        NationalId = nationalId;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    public string FirstName { get; private set; }

    public string LastName { get; private set; }

    public string Email { get; private set; }

    public string PhoneNumber { get; private set; }

    public string NationalId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public uint Version { get; private set; }

    public static Customer Create(
        string firstName,
        string lastName,
        string email,
        string phoneNumber,
        string nationalId,
        DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nationalId);

        var customer = new Customer(Guid.CreateVersion7(now), nationalId.Trim(), now);
        customer.SetProfile(firstName, lastName, email, phoneNumber);
        return customer;
    }

    public void UpdateProfile(string firstName, string lastName, string email, string phoneNumber, DateTimeOffset now)
    {
        SetProfile(firstName, lastName, email, phoneNumber);
        UpdatedAt = now;
    }

    public static string NormalizeEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        return email.Trim().ToLowerInvariant();
    }

    private void SetProfile(string firstName, string lastName, string email, string phoneNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = NormalizeEmail(email);
        PhoneNumber = phoneNumber.Trim();
    }
}
