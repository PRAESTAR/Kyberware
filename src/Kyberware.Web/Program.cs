using Kyberware.Application;
using Kyberware.Core.Mcp;
using Kyberware.Hosting;
using Kyberware.Infrastructure;
using Kyberware.Security;
using Kyberware.Shared.Configuration;
using Kyberware.Web.Authentication;
using Kyberware.Web.Endpoints;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Anti-fingerprinting: Kestrel nepridáva hlavičku Server (ADR-0008). Pri hostovaní cez
// IIS in-process treba navyše removeServerHeader vo web.config (IIS 10+).
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Centrálny config (kyberware.json) je jediný zdroj pravdy. Načítavame ho z output
// adresára (kam ho linkuje MSBuild), takže funguje pri `dotnet run` aj po publishi.
// ENV premenné a command-line sa znovu pridávajú na koniec, aby si držali prednosť
// (override secretov / produkčných hodnôt).
var configDir = AppContext.BaseDirectory;
// reloadOnChange len v Develop — v produkcii nepotrebujeme FileSystemWatcher vlákna (config sa mení reštartom).
var reloadConfig = builder.Environment.IsDevelopment();
builder.Configuration
    .AddJsonFile(Path.Combine(configDir, "kyberware.json"), optional: false, reloadOnChange: reloadConfig)
    .AddJsonFile(Path.Combine(configDir, $"kyberware.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: reloadConfig)
    .AddJsonFile(Path.Combine(configDir, "kyberware.Local.json"), optional: true, reloadOnChange: reloadConfig)
    .AddEnvironmentVariables()
    .AddCommandLine(args);

// Serilog z centrálneho configu; meno aplikácie nastavujeme programovo (per hostiteľ).
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "Kyberware.Web"));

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

// Admin minimal-API
builder.Services.AddEndpointsApiExplorer();

// Hardening (ADR-0008): globálny per-IP rate limiter.
builder.Services.AddKyberwareRateLimiting();

// MCP — riadiace bezpečnostné jadro (ADR-0014). Vždy zapojené; správanie riadi Mcp:Mode (default Off,
// seed Passive). Default Passive len pozoruje (žiadne zasahovanie).
builder.Services.AddKyberwareMcpCore(builder.Configuration);

// Krypto vrstva (ADR-0009) — sprístupní okrem iného Argon2id hasher pre master heslo control plane MCP.
builder.Services.AddKyberwareCryptography();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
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

// Admin endpointy. Health je vždy anonymný (liveness probe).
var adminGroup = app.MapGroup("/api/admin");
adminGroup.MapAdminHealthEndpoints();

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
}

// Pre-alpha: web (okrem /api) zatiaľ nič nezobrazuje — každá iná cesta vráti prázdne HTTP 200.
// Keď je Authentication:Enabled = true, tento fallback spadá pod FallbackPolicy (vyžaduje login),
// takže root najprv presmeruje na Microsoft SSO a až po prihlásení vráti prázdne 200.
// SPA sa zapne neskôr vrátením UseBlazorFrameworkFiles() + UseStaticFiles() a MapFallbackToFile("index.html").
app.MapFallback(() => Results.Ok());

app.Run();

/// <summary>
/// Zverejnené pre integračné testy (WebApplicationFactory&lt;Program&gt;).
/// </summary>
public partial class Program { }
