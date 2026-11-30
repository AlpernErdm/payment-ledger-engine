using System.Text.Json.Serialization;
using PaymentLedger.Api.Security;
using PaymentLedger.Infrastructure.Persistence;

namespace PaymentLedger.Api.Infrastructure;

internal static class ApiServiceCollectionExtensions
{
    public const string ReadinessTag = "ready";

    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services
            .AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
                options.JsonSerializerOptions.Converters.Add(new MoneyJsonConverter());
            });

        services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsConventions.Customize);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddApiSecurity();
        services.AddApiRateLimiting();
        services.AddOpenApi(options => options.AddDocumentTransformer<OpenApiDocumentTransformer>());

        services.AddHealthChecks().AddDbContextCheck<LedgerDbContext>("database", tags: [ReadinessTag]);

        return services;
    }
}
