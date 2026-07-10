using Kyberware.Core.Mcp;
using Kyberware.Hosting;
using Kyberware.Security.Passwords;
using Microsoft.Extensions.Options;

namespace Kyberware.Api.Endpoints;

/// <summary>
/// Control plane MCP (ADR-0014) — ovládanie MCP **mimo SSO**, cez jedno **master heslo** (hlavička
/// <c>X-Mcp-Master</c>, overené Argon2id proti sealed verifieru <c>Mcp:Control:Verifier</c>). Umožňuje
/// beh-time prepnúť režim a (human-in-the-loop) zapnúť/zrušiť **lockdown**. Tieto cesty sú vyňaté z MCP
/// edge seamu (aby sa dal lockdown zrušiť). Ak verifier nie je nastavený, control plane je **vypnutý**.
/// </summary>
public static class AdminMcpControlEndpoints
{
    public static IEndpointRouteBuilder MapAdminMcpControlEndpoints(this IEndpointRouteBuilder app)
    {
        // AllowAnonymous: control plane je zámerne MIMO SSO (break-glass, ADR-0014) — bez toho by
        // FallbackPolicy (RequireAuthenticatedUser pri zapnutej auth) vyžadovala Entra JWT a strážca
        // by závisel od stráženého IdP. Vlastný gate je master heslo vo filtri nižšie (raz pre celú
        // skupinu — handlery už autorizáciu neriešia).
        // RequireRateLimiting: overenie master hesla je Argon2id (memory-hard, 64 MB na výpočet) na
        // anonymnom endpointe — politika stropuje SÚBEŽNOSŤ, aby distribuovaný útok nezhodil proces
        // alokáciami (viď RateLimitingExtensions.McpControlPolicy).
        var group = app.MapGroup("/mcp/control")
            .ExcludeFromDescription()
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingExtensions.McpControlPolicy);

        group.AddEndpointFilter(async (invocation, next) =>
        {
            var http = invocation.HttpContext;
            var options = http.RequestServices.GetRequiredService<IOptions<McpOptions>>().Value;
            var hasher = http.RequestServices.GetRequiredService<IPasswordHasher>();

            return IsAuthorized(http, options, hasher) ? await next(invocation) : Results.Unauthorized();
        });

        group.MapGet("/status", (IMcpGovernor governor, IMcpControlState state) =>
            Results.Ok(new
            {
                mode = governor.Mode.ToString(),
                modeOverride = state.ModeOverride?.ToString(),
                lockedDown = state.IsLockedDown,
            }));

        group.MapPost("/mode", (IMcpControlState state, McpModeRequest body) =>
        {
            if (!Enum.TryParse<McpMode>(body.Mode, ignoreCase: true, out var mode))
            {
                return Results.BadRequest("Neplatný režim (Off/Passive/Active).");
            }

            state.ModeOverride = mode;
            return Results.Ok(new { modeOverride = mode.ToString() });
        });

        group.MapPost("/lockdown", (IMcpControlState state, McpLockdownRequest body) =>
        {
            // Human-in-the-loop: lockdown zapína/zrušuje výhradne tu (potvrdené človekom s master heslom).
            state.IsLockedDown = body.Enabled;
            return Results.Ok(new { lockedDown = state.IsLockedDown });
        });

        return app;
    }

    private static bool IsAuthorized(HttpContext context, McpOptions options, IPasswordHasher hasher)
    {
        if (string.IsNullOrEmpty(options.ControlVerifier))
        {
            return false; // control plane nie je nastavený (žiadne master heslo)
        }

        var provided = context.Request.Headers["X-Mcp-Master"].ToString();
        return !string.IsNullOrEmpty(provided) && hasher.Verify(provided, options.ControlVerifier);
    }
}

internal sealed record McpModeRequest(string Mode);

internal sealed record McpLockdownRequest(bool Enabled);
