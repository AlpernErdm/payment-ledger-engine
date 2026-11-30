using System.Text.RegularExpressions;
using FluentValidation;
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

internal sealed class DepositRequestValidator : AbstractValidator<DepositRequest>
{
    public DepositRequestValidator()
    {
        RuleFor(request => request.AccountId).RequiredId();
        RuleFor(request => request.Amount).TransactionAmount();
        RuleFor(request => request.Description).Description();
    }
}

internal sealed class WithdrawalRequestValidator : AbstractValidator<WithdrawalRequest>
{
    public WithdrawalRequestValidator()
    {
        RuleFor(request => request.AccountId).RequiredId();
        RuleFor(request => request.Amount).TransactionAmount();
        RuleFor(request => request.Description).Description();
    }
}

internal sealed class TransferRequestValidator : AbstractValidator<TransferRequest>
{
    public TransferRequestValidator()
    {
        RuleFor(request => request.SourceAccountId).RequiredId();
        RuleFor(request => request.DestinationAccountId)
            .RequiredId()
            .NotEqual(request => request.SourceAccountId)
            .WithMessage("Source and destination accounts must be different.");
        RuleFor(request => request.Amount).TransactionAmount();
        RuleFor(request => request.Description).Description();
    }
}

internal sealed class TransactionHistoryQueryValidator : AbstractValidator<TransactionHistoryQuery>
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
