using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using PaymentLedger.Api.Security;
using PaymentLedger.Infrastructure;
using PaymentLedger.Infrastructure.Persistence;
using Scalar.AspNetCore;
using Serilog;

namespace PaymentLedger.Api.Infrastructure;

internal static class ApiPipelineExtensions
{
    public static async Task ApplyDatabaseMigrationsAsync(this WebApplication app)
    {
        var databaseOptions = app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (databaseOptions.ApplyMigrationsOnStartup)
        {
            await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
        }
    }

    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseSerilogRequestLogging(options => options.EnrichDiagnosticContext = (diagnostics, httpContext) =>
            diagnostics.Set("ClientId", httpContext.User.FindFirst(AccessTokenIssuer.SubjectClaim)?.Value ?? "anonymous"));

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        if (!app.Environment.IsProduction())
        {
            app.MapOpenApi().AllowAnonymous();
            app.MapScalarApiReference().AllowAnonymous();
        }

        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous()
            .DisableRateLimiting();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains(ApiServiceCollectionExtensions.ReadinessTag),
            })
            .AllowAnonymous()
            .DisableRateLimiting();

        app.MapControllers();
        return app;
    }
}
