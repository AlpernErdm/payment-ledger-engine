using PaymentLedger.Api.Infrastructure;
using PaymentLedger.Application;
using PaymentLedger.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = 64 * 1024);

builder.Services
    .AddApplication()
    .AddInfrastructure()
    .AddApiServices();

var app = builder.Build();

await app.ApplyDatabaseMigrationsAsync();
app.UseApiPipeline();

await app.RunAsync();

public partial class Program;
