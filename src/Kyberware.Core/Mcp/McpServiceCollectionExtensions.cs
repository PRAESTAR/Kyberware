using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// DI registrácia jadra MCP (ADR-0014). **Vždy zapojené** v kompozičnom koreni hostiteľa —
/// správanie riadi len config (<c>Mcp:Mode</c>), nie skladanie projektu.
/// </summary>
public static class McpServiceCollectionExtensions
{
    /// <summary>Zaregistruje konfiguráciu, audit sink a (F1) pasívne jadro MCP.</summary>
    public static IServiceCollection AddKyberwareMcpCore(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Manuálne naviazanie (len 2 polia) — bez závislosti na options-binder balíku.
        var section = configuration.GetSection(McpOptions.SectionName);
        var options = new McpOptions
        {
            Mode = Enum.TryParse<McpMode>(section["Mode"], ignoreCase: true, out var mode) ? mode : McpMode.Off,
            FailMode = Enum.TryParse<McpFailMode>(section["FailMode"], ignoreCase: true, out var failMode) ? failMode : McpFailMode.Open,
        };

        services.AddSingleton(Options.Create(options));
        services.AddSingleton<IMcpAuditSink, LoggerMcpAuditSink>();
        services.AddSingleton<IMcpGovernor, PassiveMcpGovernor>();

        return services;
    }
}
