using System.Text.RegularExpressions;
using FluentValidation;
using PaymentLedger.Application.Accounts;
using PaymentLedger.Application.Common.Validation;

namespace PaymentLedger.Application.Transactions;

public static partial class IdempotencyKey
{
    public const string HeaderName = "Idempotency-Key";
    public const int MaxLength = 64;

    public static bool IsValid(string key) => key.Length <= MaxLength && AllowedCharacters().IsMatch(key);

    [GeneratedRegex("^[A-Za-z0-9._:-]+$")]
    private static partial Regex AllowedCharacters();
}

internal sealed class DepositRequestValidator : RequestValidator<DepositRequest>
{
    public DepositRequestValidator()
    {
        RuleFor(request => request.AccountId).RequiredId();
        RuleFor(request => request.Amount).TransactionAmount();
        RuleFor(request => request.Description).Description();
    }
}

internal sealed class WithdrawalRequestValidator : RequestValidator<WithdrawalRequest>
{
    public WithdrawalRequestValidator()
    {
        RuleFor(request => request.AccountId).RequiredId();
        RuleFor(request => request.Amount).TransactionAmount();
        RuleFor(request => request.Description).Description();
    }
}

internal sealed class TransferRequestValidator : RequestValidator<TransferRequest>
{
    public TransferRequestValidator()
    {
        RuleFor(request => request.SourceAccountId).RequiredId();
        RuleFor(request => request)
            .Must(request => request.DestinationAccountId.HasValue != HasAccountNumber(request))
            .OverridePropertyName("destinationAccountId")
            .WithMessage("Provide either a destination account id or a destination account number.");
        RuleFor(request => request.DestinationAccountId)
            .NotEqual(Guid.Empty)
            .NotEqual(request => (Guid?)request.SourceAccountId)
            .WithMessage("Source and destination accounts must be different.")
            .When(request => request.DestinationAccountId.HasValue);
        RuleFor(request => request.DestinationAccountNumber)
            .Must(number => AccountNumberFormat.IsValid(AccountNumberFormat.Normalize(number)))
            .WithMessage("Destination account number must be 16 digits.")
            .When(HasAccountNumber);
        RuleFor(request => request.Amount).TransactionAmount();
        RuleFor(request => request.Description).Description();
    }

    private static bool HasAccountNumber(TransferRequest request) => !string.IsNullOrWhiteSpace(request.DestinationAccountNumber);
}

internal sealed class TransactionHistoryQueryValidator : RequestValidator<TransactionHistoryQuery>
{
    public TransactionHistoryQueryValidator()
    {
        this.Paging();

        RuleFor(query => query.From)
            .LessThan(query => query.To)
            .When(query => query.From.HasValue && query.To.HasValue)
            .WithMessage("'from' must be earlier than 'to'.");

        RuleFor(query => query.MinAmount).GreaterThanOrEqualTo(0);

        RuleFor(query => query.MaxAmount)
            .GreaterThanOrEqualTo(query => query.MinAmount)
            .When(query => query.MinAmount.HasValue && query.MaxAmount.HasValue)
            .WithMessage("'maxAmount' must be greater than or equal to 'minAmount'.");

        RuleFor(query => query.Type).IsInEnum();
        RuleFor(query => query.Status).IsInEnum();
        RuleFor(query => query.SortBy).IsInEnum();
        RuleFor(query => query.SortDirection).IsInEnum();
    }
}
