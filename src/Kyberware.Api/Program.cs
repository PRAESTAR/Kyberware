using Kyberware.Api.Authentication;
using Kyberware.Api.ClientCompatibility;
using Kyberware.Api.Endpoints;
using Kyberware.Application;
using Kyberware.Core.Mcp;
using Kyberware.Hosting;
using Kyberware.Infrastructure;
using Kyberware.Security;
using Kyberware.Shared.Configuration;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Anti-fingerprinting: Kestrel nepridáva hlavičku Server (ADR-0008). Pri hostovaní cez
// IIS in-process treba navyše removeServerHeader vo web.config (IIS 10+).
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Centrálny config (kyberware.json).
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

// Krypto vrstva (ADR-0009) — sprístupní okrem iného Argon2id hasher pre master heslo control plane MCP.
builder.Services.AddKyberwareCryptography();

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

// Kompatibilita natívneho klienta (desktop/mobil, ADR-0019 bod 4) — vypnutá, kým nie je
// nastavená Client:MinSupportedVersion; bez hlavičky X-Client-Version sa nedotýka iných volaní.
app.UseKyberwareClientCompatibility(builder.Configuration["Client:MinSupportedVersion"]);

app.UseHttpsRedirection();

app.UseRouting();
app.UseRateLimiter();

if (authEnabled)
{
    app.UseKyberwareAuthentication();
}

app.MapControllers();

// Admin endpointy (ADR-0019: presunuté z Kyberware.Web, verzované pod /api/v1/admin —
// Kyberware.Api je odteraz jediný API hostiteľ pre desktop klienta, mobil aj integrácie).
var adminGroup = app.MapGroup("/api/v1/admin");

// Control plane MCP — mimo SSO (master heslo), vždy namapované. Vypnutý ak Mcp:Control:Verifier prázdny.
adminGroup.MapAdminMcpControlEndpoints();

// Diagnostické endpointy (efektívny config + detailné info + stav MCP) odhaľujú citlivé veci
// (config strom, commit, stav auth) → mapujú sa IBA keď je zapnutá auth (za loginom) alebo
// v Development (tam anonymne — lokálny vývoj bez SSO). V produkcii s vypnutou auth sa nemapujú.
if (authEnabled || app.Environment.IsDevelopment())
{
    var diagnostics = adminGroup.MapGroup(string.Empty);
    if (authEnabled)
    {
        // Gate sa aplikuje na celú skupinu tu (nie v endpointoch) — endpoint s authorization
        // metadátami bez UseAuthorization middleware (auth vypnutá) by inak padal na 500.
        diagnostics.RequireAuthorization();
    }

    diagnostics.MapAdminConfigurationEndpoints();
    diagnostics.MapAdminInfoEndpoints();
    diagnostics.MapAdminMcpEndpoints();
    diagnostics.MapAdminUsersEndpoints();
}

app.Run();

/// <summary>
/// Zverejnené pre integračné testy (WebApplicationFactory&lt;Program&gt;).
/// </summary>
public partial class Program { }
