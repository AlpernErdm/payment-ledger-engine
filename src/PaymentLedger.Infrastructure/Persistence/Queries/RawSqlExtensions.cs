using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace PaymentLedger.Infrastructure.Persistence.Queries;

internal static class RawSqlExtensions
{
    public static async Task<IReadOnlyList<TRow>> QueryAsync<TRow>(
        this LedgerDbContext dbContext,
        string sql,
        IEnumerable<NpgsqlParameter> parameters,
        Func<DbDataReader, TRow> map,
        CancellationToken cancellationToken)
    {
        await dbContext.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = dbContext.Database.GetDbConnection().CreateCommand();
            command.CommandText = sql;
            command.CommandTimeout = dbContext.Database.GetCommandTimeout() ?? command.CommandTimeout;
            command.Transaction = dbContext.Database.CurrentTransaction?.GetDbTransaction();
            command.Parameters.AddRange(parameters.ToArray());

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var rows = new List<TRow>();
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(map(reader));
            }

            return rows;
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }

    public static T Get<T>(this DbDataReader reader, string column) => reader.GetFieldValue<T>(reader.GetOrdinal(column));

    public static TEnum GetEnum<TEnum>(this DbDataReader reader, string column)
        where TEnum : struct, Enum =>
        Enum.Parse<TEnum>(reader.Get<string>(column));
}
