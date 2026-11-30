using System.Text.Json;
using FluentValidation;
using PaymentLedger.Domain.Common;

namespace PaymentLedger.Application.Common.Validation;

internal static class ValidatorExtensions
{
    public static async Task<Result> ValidateToResultAsync<T>(
        this IValidator<T> validator,
        T instance,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(instance, cancellationToken);
        if (validationResult.IsValid)
        {
            return Result.Success();
        }

        var failures = validationResult.Errors
            .GroupBy(failure => JsonNamingPolicy.CamelCase.ConvertName(failure.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray());

        return new ValidationError(failures);
    }
}
