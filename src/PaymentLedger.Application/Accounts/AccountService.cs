using FluentValidation;
using PaymentLedger.Application.Abstractions.Identifiers;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;
using PaymentLedger.Domain.Accounts;
using PaymentLedger.Domain.Common;
using PaymentLedger.Domain.Customers;

namespace PaymentLedger.Application.Accounts;

public interface IAccountService
{
    Task<Result<AccountResponse>> OpenAsync(Guid customerId, OpenAccountRequest request, CancellationToken cancellationToken);

    Task<Result<AccountResponse>> GetByIdAsync(Guid accountId, CancellationToken cancellationToken);

    Task<Result<IReadOnlyList<AccountResponse>>> ListByCustomerAsync(Guid customerId, CancellationToken cancellationToken);

    Task<Result<AccountResponse>> ChangeStatusAsync(
        Guid accountId,
        ChangeAccountStatusRequest request,
        CancellationToken cancellationToken);

    Task<Result<RecipientResponse>> LookupRecipientAsync(string accountNumber, CancellationToken cancellationToken);
}

internal sealed class AccountService(
    IAccountRepository accounts,
    ICustomerRepository customers,
    IAccountQueries accountQueries,
    IUnitOfWork unitOfWork,
    IAccountNumberGenerator accountNumberGenerator,
    IValidator<OpenAccountRequest> openValidator,
    IValidator<ChangeAccountStatusRequest> statusValidator,
    AccessGuard accessGuard,
    TimeProvider timeProvider) : IAccountService
{
    public async Task<Result<RecipientResponse>> LookupRecipientAsync(string accountNumber, CancellationToken cancellationToken)
    {
        var normalized = AccountNumberFormat.Normalize(accountNumber);
        if (!AccountNumberFormat.IsValid(normalized))
        {
            return ValidationError.For("accountNumber", "Account number must be 16 digits.");
        }

        var holder = await accountQueries.FindHolderByNumberAsync(normalized, cancellationToken);
        if (holder is null)
        {
            return AccountErrors.NotFoundByNumber(normalized);
        }

        return new RecipientResponse(holder.AccountNumber, holder.Currency, holder.Status, NameMasking.Mask(holder.FirstName, holder.LastName));
    }

    public async Task<Result<AccountResponse>> OpenAsync(
        Guid customerId,
        OpenAccountRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await openValidator.ValidateToResultAsync(request, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        if (!accessGuard.CanAccessCustomer(customerId) || !await customers.ExistsAsync(customerId, cancellationToken))
        {
            return CustomerErrors.NotFound(customerId);
        }

        var account = Account.Open(
            customerId,
            accountNumberGenerator.Generate(),
            request.Currency!.Value,
            timeProvider.GetUtcNow());

        accounts.Add(account);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return account.ToResponse();
    }

    public async Task<Result<AccountResponse>> GetByIdAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var account = await accountQueries.GetByIdAsync(accountId, cancellationToken);
        return account is null || !accessGuard.CanAccessCustomer(account.CustomerId) ? AccountErrors.NotFound(accountId) : account;
    }

    public async Task<Result<IReadOnlyList<AccountResponse>>> ListByCustomerAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        if (!accessGuard.CanAccessCustomer(customerId) || !await customers.ExistsAsync(customerId, cancellationToken))
        {
            return CustomerErrors.NotFound(customerId);
        }

        var customerAccounts = await accountQueries.ListByCustomerAsync(customerId, cancellationToken);
        return Result.Success(customerAccounts);
    }

    public async Task<Result<AccountResponse>> ChangeStatusAsync(
        Guid accountId,
        ChangeAccountStatusRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await statusValidator.ValidateToResultAsync(request, cancellationToken);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        return await unitOfWork.ExecuteInTransactionAsync<Result<AccountResponse>>(
            async token =>
            {
                var lockedAccounts = await accounts.LockForUpdateAsync([accountId], token);
                if (!lockedAccounts.TryGetValue(accountId, out var account))
                {
                    return AccountErrors.NotFound(accountId);
                }

                account.ChangeStatus(request.Status!.Value, timeProvider.GetUtcNow());
                await unitOfWork.SaveChangesAsync(token);

                return account.ToResponse();
            },
            cancellationToken);
    }
}
