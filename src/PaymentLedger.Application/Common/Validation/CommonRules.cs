using FluentValidation;
using PaymentLedger.Domain.Common;

namespace PaymentLedger.Application.Common.Validation;

internal static class CommonRules
{
    public const int DescriptionMaxLength = 250;

    public static IRuleBuilderOptions<T, decimal> TransactionAmount<T>(this IRuleBuilder<T, decimal> rule) =>
        rule
            .GreaterThan(0).WithMessage("Amount must be greater than zero.")
            .LessThanOrEqualTo(MoneyRules.MaxTransactionAmount)
            .WithMessage($"Amount cannot exceed {MoneyRules.MaxTransactionAmount}.")
            .Must(MoneyRules.HasValidPrecision)
            .WithMessage($"Amount cannot have more than {MoneyRules.DecimalPlaces} decimal places.");

    public static IRuleBuilderOptions<T, string?> Description<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(DescriptionMaxLength);

    public static IRuleBuilderOptions<T, Guid> RequiredId<T>(this IRuleBuilder<T, Guid> rule) =>
        rule.NotEmpty().WithMessage("'{PropertyName}' is required.");

    public static void Paging<T>(this AbstractValidator<T> validator)
        where T : PagedQuery
    {
        validator.RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        validator.RuleFor(query => query.PageSize).InclusiveBetween(1, PagedQuery.MaxPageSize);
    }
}
