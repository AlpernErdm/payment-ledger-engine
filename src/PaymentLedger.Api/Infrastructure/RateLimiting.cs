using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using PaymentLedger.Api.Security;

namespace PaymentLedger.Api.Infrastructure;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    [Range(1, 1_000_000)]
    public int GlobalPermitLimit { get; init; } = 600;

    [Range(1, 1_000_000)]
    public int TransactionPermitLimit { get; init; } = 120;

    [Range(1, 1_000)]
    public int TokenPermitLimit { get; init; } = 10;

    [Range(1, 3600)]
    public int WindowSeconds { get; init; } = 60;
}

public static class RateLimitPolicies
{
    public const string Transactions = "transactions";
    public const string Token = "token";
}

internal static class RateLimitingServiceCollectionExtensions
{
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((limiter, settings) => Configure(limiter, settings.Value));

        return services;
    }

    private static void Configure(RateLimiterOptions limiter, RateLimitingOptions settings)
    {
        var window = TimeSpan.FromSeconds(settings.WindowSeconds);

        limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            FixedWindow(ClientPartitionKey(context), settings.GlobalPermitLimit, window));

        limiter.AddPolicy(RateLimitPolicies.Transactions, context =>
            FixedWindow(ClientPartitionKey(context), settings.TransactionPermitLimit, window));

        limiter.AddPolicy(RateLimitPolicies.Token, context =>
            FixedWindow(RemoteAddress(context), settings.TokenPermitLimit, window));

        limiter.OnRejected = WriteRejectionAsync;
    }

    private static RateLimitPartition<string> FixedWindow(string partitionKey, int permitLimit, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
        });

    private static string ClientPartitionKey(HttpContext context) =>
        context.User.FindFirst(AccessTokenIssuer.SubjectClaim)?.Value is { } clientId
            ? $"client:{clientId}"
            : $"ip:{RemoteAddress(context)}";

    private static string RemoteAddress(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            httpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        var problemDetailsService = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many requests",
                Detail = "The rate limit for this client has been exceeded. Retry after the indicated delay.",
            },
        });
    }
}
