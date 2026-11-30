namespace PaymentLedger.Application.Abstractions.Identifiers;

public interface ITransactionReferenceGenerator
{
    string Generate(DateTimeOffset timestamp);
}
