namespace PaymentLedger.Application.Common;

public readonly record struct DateRange(DateTimeOffset From, DateTimeOffset To)
{
    public static readonly TimeSpan DefaultSpan = TimeSpan.FromDays(30);
    public static readonly TimeSpan MaxSpan = TimeSpan.FromDays(366);

    public static DateRange Resolve(DateTimeOffset? from, DateTimeOffset? to, DateTimeOffset now)
    {
        var end = to ?? now;
        var start = from ?? end - DefaultSpan;
        return new DateRange(start.ToUniversalTime(), end.ToUniversalTime());
    }
}
