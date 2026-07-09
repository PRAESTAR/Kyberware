using Kyberware.Core.Mcp;

namespace Kyberware.Api.Endpoints;

/// <summary>
/// Admin endpoint pre stav MCP (dashboard dáta, fáza F5) — režim, počítadlá a posledné signály
/// (**bez PII**). Prístup riadi hostiteľ na úrovni skupiny (<c>Program.cs</c>): za loginom keď je
/// auth zapnutá; v Development bez auth anonymne; v produkcii bez auth sa nemapuje.
/// Vizuálny dashboard je mimo scope tejto verzie (rieši sa v desktop klientovi, ADR-0019);
/// toto je dátový endpoint.
/// </summary>
public static class AdminMcpEndpoints
{
    public static IEndpointRouteBuilder MapAdminMcpEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/mcp", (IMcpGovernor governor, IMcpStatus status) =>
        {
            var snapshot = status.GetSnapshot();
            return Results.Ok(new
            {
                mode = governor.Mode.ToString(),
                enabled = governor.IsEnabled,
                total = snapshot.Total,
                alerts = snapshot.Alerts,
                recent = snapshot.Recent,
            });
        })
        .WithName("GetMcpStatus")
        .WithDescription("Stav MCP — režim, počítadlá a posledné signály (bez PII).");

        return app;
    }
}
