using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace PaymentLedger.Infrastructure.Persistence;

internal static class LedgerDbContextConfigurator
{
    private static readonly string[] AdditionalTransientErrorCodes =
    [
        PostgresErrorCodes.SerializationFailure,
        PostgresErrorCodes.DeadlockDetected,
        PostgresErrorCodes.LockNotAvailable,
    ];

    public static DbContextOptionsBuilder Configure(
        DbContextOptionsBuilder builder,
        string connectionString,
        DatabaseOptions options) =>
        builder
            .UseNpgsql(
                WithServerSettings(connectionString, options),
                npgsql => npgsql
                    .CommandTimeout(options.CommandTimeoutSeconds)
                    .EnableRetryOnFailure(options.MaxRetryCount, TimeSpan.FromSeconds(2), AdditionalTransientErrorCodes)
                    .MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention();

    private static string WithServerSettings(string connectionString, DatabaseOptions options)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var lockTimeout = $"-c lock_timeout={options.LockTimeoutSeconds * 1000}";
        builder.Options = string.IsNullOrWhiteSpace(builder.Options) ? lockTimeout : $"{builder.Options} {lockTimeout}";
        return builder.ConnectionString;
    }
}
