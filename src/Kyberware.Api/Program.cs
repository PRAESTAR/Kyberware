using Kyberware.Api.Authentication;
using Kyberware.Application;
using Kyberware.Core.Mcp;
using Kyberware.Hosting;
using Kyberware.Infrastructure;
using Kyberware.Shared.Configuration;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Anti-fingerprinting: Kestrel nepridáva hlavičku Server (ADR-0008). Pri hostovaní cez
// IIS in-process treba navyše removeServerHeader vo web.config (IIS 10+).
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Centrálny config (kyberware.json) — rovnaký súbor zdieľaný s Kyberware.Web.
// ENV premenné a command-line sa pridávajú nakoniec kvôli prednosti (override).
var configDir = AppContext.BaseDirectory;
// reloadOnChange len v Develop — v produkcii nepotrebujeme FileSystemWatcher vlákna (config sa mení reštartom).
var reloadConfig = builder.Environment.IsDevelopment();
builder.Configuration
    .AddJsonFile(Path.Combine(configDir, "kyberware.json"), optional: false, reloadOnChange: reloadConfig)
    .AddJsonFile(Path.Combine(configDir, $"kyberware.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: reloadConfig)
    .AddJsonFile(Path.Combine(configDir, "kyberware.Local.json"), optional: true, reloadOnChange: reloadConfig)
    .AddEnvironmentVariables()
    .AddCommandLine(args);

// Serilog z centrálneho configu; meno aplikácie per hostiteľ.
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "Kyberware.Api"));

// Typovaný a validovaný centrálny config (fail-fast pri štarte).
builder.Services.AddSingleton<IValidateOptions<KyberwareOptions>, KyberwareOptionsValidator>();
builder.Services.AddOptions<KyberwareOptions>()
    .Bind(builder.Configuration)
    .ValidateOnStart();

// Aplikačná a infraštruktúrna vrstva
builder.Services.AddKyberwareApplication();
builder.Services.AddKyberwareInfrastructure(builder.Configuration);

// Microsoft Entra SSO — registruje sa iba ak Authentication:Enabled = true
var authEnabled = builder.Services.AddKyberwareAuthentication(builder.Configuration);

// API + OpenAPI (natívne v .NET 10). Verejné endpointy sú verzované pod /api/v1 (ADR-0016).
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Strojovo-čitateľné chyby (RFC 7807 ProblemDetails) — mobilní (iOS/Android) aj iní klienti.
builder.Services.AddProblemDetails();

// Hardening (ADR-0008): globálny per-IP rate limiter.
builder.Services.AddKyberwareRateLimiting();

// MCP — riadiace bezpečnostné jadro (ADR-0014). Vždy zapojené; správanie riadi Mcp:Mode. F1: pozoruje.
builder.Services.AddKyberwareMcpCore(builder.Configuration);

builder.Services.AddOpenApi("v1", options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Kyberware API";
        document.Info.Version = "v1";
        document.Info.Description = "REST API pre Kyberware platformu (integračné rozhrania).";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// Pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // Chyby ako ProblemDetails (RFC 7807) + HSTS (TLS pre iOS ATS / Android network security).
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseSerilogRequestLogging();
app.UseKyberwareSecurityHeaders();

// MCP edge seam — pozoruje každý request (Off = nepridá sa). F1: žiadny vplyv na odpoveď.
app.UseKyberwareMcp();

app.UseHttpsRedirection();

app.UseRouting();
app.UseRateLimiter();

if (authEnabled)
{
    app.UseKyberwareAuthentication();
}

app.MapControllers();

app.Run();

/// <summary>
/// Zverejnené pre integračné testy (WebApplicationFactory&lt;Program&gt;).
/// </summary>
public partial class Program { }
