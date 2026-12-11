using Microsoft.AspNetCore.Authentication.JwtBearer;
using Serilog;
using Serilog.Core;
using Serilog.Formatting.Compact;
using Serilog.Formatting.Display;
using SupportPilot.Api.Auth;
using SupportPilot.Api.Chat;
using SupportPilot.Api.DemoShop;
using SupportPilot.Api.Documents;
using SupportPilot.Api.Hosting;
using SupportPilot.Api.Logging;
using SupportPilot.Api.OpenApi;
using SupportPilot.Api.RateLimiting;
using SupportPilot.Api.Search;
using SupportPilot.Api.SiteKeys;
using SupportPilot.Api.Tenancy;
using SupportPilot.Api.Tools;
using SupportPilot.Api.Usage;
using SupportPilot.Api.Users;
using SupportPilot.Api.Widget;
using SupportPilot.Infrastructure;
using SupportPilot.Infrastructure.Ai;
using SupportPilot.Infrastructure.Auth;
using SupportPilot.Infrastructure.Chat;
using SupportPilot.Infrastructure.Documents.Chunking;
using SupportPilot.Infrastructure.Documents.Processing;
using SupportPilot.Infrastructure.Limits;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Search;
using SupportPilot.Infrastructure.Tenancy;
using SupportPilot.Infrastructure.Tools;
using SupportPilot.Infrastructure.Usage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ILogEventEnricher, RoutePathEnricher>();
builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.With<SensitiveDataEnricher>()
    .WriteTo.Console(builder.Environment.IsDevelopment()
        ? new MessageTemplateTextFormatter("[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {SourceContext}: {Message:lj}{NewLine}{Exception}")
        : new RenderedCompactJsonFormatter()));

var connectionString = PostgresConnectionString.Normalize(builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is not configured."));

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentTenant, HttpCurrentTenant>();
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<ChunkingOptions>()
    .Bind(builder.Configuration.GetSection(ChunkingOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<DocumentProcessingOptions>()
    .Bind(builder.Configuration.GetSection(DocumentProcessingOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<EmbeddingOptions>()
    .Bind(builder.Configuration.GetSection(EmbeddingOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<AiProviderOptions>()
    .Bind(builder.Configuration.GetSection(AiProviderOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<SearchOptions>()
    .Bind(builder.Configuration.GetSection(SearchOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<ChatSettings>()
    .Bind(builder.Configuration.GetSection(ChatSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<UsageOptions>()
    .Bind(builder.Configuration.GetSection(UsageOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<ToolOptions>()
    .Bind(builder.Configuration.GetSection(ToolOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<TokenLimitOptions>()
    .Bind(builder.Configuration.GetSection(TokenLimitOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<RateLimitingOptions>()
    .Bind(builder.Configuration.GetSection(RateLimitingOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSupportPilotRateLimiting();
builder.Services.ConfigureOptions<JwtBearerOptionsSetup>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddAuthorization();
builder.Services.AddCors(options => options.AddPolicy(WidgetEndpoints.CorsPolicy, policy => policy
    .AllowAnyOrigin()
    .WithMethods("GET", "POST")
    .WithHeaders("Content-Type", SiteKeyFilter.HeaderName)
    .SetPreflightMaxAge(TimeSpan.FromMinutes(10))));

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<BearerSecuritySchemeTransformer>();
});
builder.Services.AddValidation();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddHealthChecks()
    .AddDbContextCheck<SupportPilotDbContext>();

var app = builder.Build();

await app.MigrateDatabaseAsync();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging(options => options.EnrichDiagnosticContext = RequestLogEnricher.Enrich);
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SupportPilot API");
        options.EnablePersistAuthorization();
    });
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapDocumentEndpoints();
app.MapSearchEndpoints();
app.MapChatEndpoints();
app.MapSiteKeyEndpoints();
app.MapWidgetEndpoints();
app.MapUsageEndpoints();
app.MapToolEndpoints();
app.MapDemoShopEndpoints();
app.MapAdminApp();

await app.RunAsync();
