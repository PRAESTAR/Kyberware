using Kyberware.Core.Mcp.Rules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
            AlertThreshold = int.TryParse(section["AlertThreshold"], out var threshold) ? threshold : 70,
            BaselineWindowSeconds = int.TryParse(section["BaselineWindowSeconds"], out var window) ? window : 60,
            SoftActionThreshold = int.TryParse(section["SoftActionThreshold"], out var soft) ? soft : 150,
            BlockThreshold = int.TryParse(section["BlockThreshold"], out var block) ? block : 250,
        };

        services.AddSingleton(Options.Create(options));
        services.AddSingleton<IMcpAuditSink, LoggerMcpAuditSink>();

        // F2 — known-bad pravidlá + rule engine.
        services.AddSingleton<IMcpRule, SuspiciousPathRule>();
        services.AddSingleton<IMcpRule, ServerErrorRule>();
        services.AddSingleton<IMcpRule, AuthProbeRule>();
        services.AddSingleton<McpRuleEngine>();

        // F3 — štatistická baseline (per-subjekt akumulované riziko v rolling okne).
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IMcpBaselineStore, InMemoryMcpBaselineStore>();

        // F4 — behaviorálny detektor (eskalácia Throttle/Block; seam pre budúci ML.NET model).
        services.AddSingleton<IMcpBehavioralDetector, StatisticalBehavioralDetector>();

        services.AddSingleton<IMcpGovernor, PassiveMcpGovernor>();

        return services;
    }
}
