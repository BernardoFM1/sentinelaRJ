using System.Reflection;
using Microsoft.OpenApi;
using SentinelaRj.Api.Endpoints;
using SentinelaRj.Api.Middleware;
using SentinelaRj.Application;
using SentinelaRj.Infrastructure;
using SentinelaRj.Infrastructure.Ingestion;
using SentinelaRj.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var dynamicPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(dynamicPort)
    && int.TryParse(dynamicPort, out var parsedPort)
    && parsedPort > 0)
{
    builder.WebHost.UseUrls($"http://+:{parsedPort}");
}

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Sentinela RJ API",
        Version = "v1",
        Description = "API aberta de Inteligência de Risco Urbano (dados públicos agregados do ISP-RJ, 2014–2026) e Verificação Determinística de Comunicados (Anti-Boato e Anti-Golpe) com higienização automática de PII (LGPD). Hackathon Papo de Dev RJ 2026.",
        Contact = new OpenApiContact
        {
            Name = "Sentinela RJ — Repositório GitHub",
            Url = new Uri("https://github.com/BernardoFM1/sentinelaRJ")
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var configuredOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>();

var envOrigins = Environment.GetEnvironmentVariable("SENTINELA_ALLOWED_ORIGINS");
if (!string.IsNullOrWhiteSpace(envOrigins))
{
    configuredOrigins = envOrigins
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

var allowedOrigins = configuredOrigins is { Length: > 0 }
    ? configuredOrigins
    : ["http://localhost:5500", "http://127.0.0.1:5500", "http://localhost:8080", "http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("SentinelaCors", policy =>
    {
        if (allowedOrigins.Contains("*"))
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

// Initialize SQLite schema and automatically import official ISP-RJ CSV if empty
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var schemaInitializer = scope.ServiceProvider.GetRequiredService<SqliteSchemaInitializer>();
    var importer = scope.ServiceProvider.GetRequiredService<IspRjCsvImporter>();

    await schemaInitializer.InitializeAsync();
    var summary = await importer.ImportIfEmptyAsync();

    if (summary.Imported)
    {
        logger.LogInformation(
            "Base oficial ISP-RJ importada com sucesso: {RecordCount} registros carregados de {SourcePath}.",
            summary.RecordCount,
            summary.SourcePath);
    }
    else
    {
        logger.LogInformation(
            "Base oficial ISP-RJ já inicializada no SQLite ({RecordCount} registros disponíveis).",
            summary.RecordCount);
    }
}

app.UseExceptionHandler();
app.UseCors("SentinelaCors");

// Swagger enabled in all environments (including Production) to facilitate hackathon evaluation
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Sentinela RJ API v1");
    options.RoutePrefix = "swagger";
    options.DocumentTitle = "Sentinela RJ — Documentação OpenAPI";
});

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.MapHealthEndpoints();
app.MapMunicipalityEndpoints();
app.MapRiskEndpoints();
app.MapAlertEndpoints();
app.MapWhatsAppEndpoints();

app.Run();

public partial class Program;
