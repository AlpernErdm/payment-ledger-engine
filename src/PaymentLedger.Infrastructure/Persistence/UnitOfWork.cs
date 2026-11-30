using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using PaymentLedger.Application.Abstractions.Persistence;
using PaymentLedger.Application.Common;

namespace PaymentLedger.Infrastructure.Persistence;

internal sealed class UnitOfWork(LedgerDbContext dbContext) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException("The resource was modified by another request.", exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres)
        {
            throw new UniqueConstraintViolationException(postgres.ConstraintName, exception);
        }
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        try
        {
            return await strategy.ExecuteAsync(
                operation,
                async (context, work, token) =>
                {
                    context.ChangeTracker.Clear();
                    await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
                    var result = await work(token);
                    await transaction.CommitAsync(token);
                    return result;
                },
                verifySucceeded: null,
                cancellationToken);
        }
        catch (RetryLimitExceededException exception)
        {
            throw new ConcurrencyConflictException(
                "The operation could not be completed because the involved accounts are busy. Please retry.",
                exception);
        }
    }
}
