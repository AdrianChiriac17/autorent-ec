using AutoRent.Api.Extensions;
using AutoRent.Api.Middleware;
using AutoRent.Application;
using AutoRent.Infrastructure;
using AutoRent.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

// Local development: pick up the repository's .env (real environment variables take precedence).
DotEnvFile.LoadNearest();

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services
    .AddApplication()
    .AddInfrastructure(config, seedDevelopmentData: config.GetValue<bool>("Database:SeedDevelopmentData"))
    .AddApiProblemDetails()
    .AddExceptionHandler<AppExceptionHandler>()
    .AddJwtAuthentication(config)
    .AddAuthRateLimiting(config)
    .AddFrontendCors(config)
    .AddApiControllers()
    .AddOpenApi(options =>
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "AutoRent Craiova API";
            document.Info.Version = "v1";

            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the accessToken returned by POST /api/v1/auth/login or /register.",
            };

            return Task.CompletedTask;
        });
    });

var app = builder.Build();

if (config.GetValue<bool>("Database:MigrateOnStartup"))
{
    // Applies pending migrations (never drops data) and runs the idempotent dev seed when enabled.
    await using var db = await app.Services.GetRequiredService<IDbContextFactory<AutoRentDbContext>>().CreateDbContextAsync();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("AutoRent Craiova API")
            .AddPreferredSecuritySchemes("Bearer");
    });
}

app.UseCors(ApiServiceExtensions.FrontendCorsPolicy);
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

await app.RunAsync();

/// <summary>Exposed for WebApplicationFactory in the integration tests.</summary>
public partial class Program;
