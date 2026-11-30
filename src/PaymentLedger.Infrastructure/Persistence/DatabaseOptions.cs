using System.ComponentModel.DataAnnotations;

namespace PaymentLedger.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public const string ConnectionStringName = "Ledger";

    [Range(1, 60)]
    public int LockTimeoutSeconds { get; init; } = 5;

    [Range(1, 300)]
    public int CommandTimeoutSeconds { get; init; } = 30;

    [Range(0, 10)]
    public int MaxRetryCount { get; init; } = 3;

    public bool ApplyMigrationsOnStartup { get; init; }
}
