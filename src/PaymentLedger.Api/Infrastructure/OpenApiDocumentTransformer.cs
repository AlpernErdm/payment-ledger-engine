using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace PaymentLedger.Api.Infrastructure;

internal sealed class OpenApiDocumentTransformer : IOpenApiDocumentTransformer
{
    private const string BearerScheme = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "Payment Ledger API",
            Version = "v1",
            Description = "Customer accounts, deposits, withdrawals, transfers, transaction history and reports. "
                + "Obtain a token from POST /api/v1/auth/token and send it as 'Authorization: Bearer <token>'. "
                + "Money-moving endpoints accept an optional Idempotency-Key header.",
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "JWT access token issued by /api/v1/auth/token.",
        };

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(BearerScheme, document)] = [],
        });

        return Task.CompletedTask;
    }
}
