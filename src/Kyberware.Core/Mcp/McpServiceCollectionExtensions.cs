using Kyberware.Core.Mcp.Rules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Kyberware.Core.Mcp;

/// <summary>
/// DI registrácia jadra MCP (ADR-0014). **Vždy zapojené** v kompozičnom koreni hostiteľa —
/// správanie riadi len config (<c>Mcp:*</c>), nie skladanie projektu.
/// </summary>
public static class McpServiceCollectionExtensions
{
    /// <summary>Zaregistruje celé jadro MCP (F1–F5): pravidlá, baseline, detektor, governor, status a (opt-in) integrity.</summary>
    public static IServiceCollection AddKyberwareMcpCore(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Manuálne naviazanie — bez závislosti na options-binder balíku.
        var section = configuration.GetSection(McpOptions.SectionName);
        var honeypots = ReadArray(section, "Honeypots");
        var options = new McpOptions
        {
            Mode = Enum.TryParse<McpMode>(section["Mode"], ignoreCase: true, out var mode) ? mode : McpMode.Off,
            FailMode = Enum.TryParse<McpFailMode>(section["FailMode"], ignoreCase: true, out var failMode) ? failMode : McpFailMode.Open,
            AlertThreshold = int.TryParse(section["AlertThreshold"], out var threshold) ? threshold : 70,
            BaselineWindowSeconds = int.TryParse(section["BaselineWindowSeconds"], out var window) ? window : 60,
            SoftActionThreshold = int.TryParse(section["SoftActionThreshold"], out var soft) ? soft : 150,
            BlockThreshold = int.TryParse(section["BlockThreshold"], out var block) ? block : 250,
            Honeypots = honeypots.Length > 0 ? honeypots : McpOptions.DefaultHoneypots,
            CanaryTokens = ReadArray(section, "CanaryTokens"),
            IntegrityEnabled = bool.TryParse(section["IntegrityEnabled"], out var integrity) && integrity,
            IntegrityIntervalSeconds = int.TryParse(section["IntegrityIntervalSeconds"], out var interval) ? interval : 300,
            IntegrityPaths = ReadArray(section, "IntegrityPaths"),
            ControlVerifier = section["Control:Verifier"] ?? string.Empty,
        };

        services.AddSingleton(Options.Create(options));

        // Audit: logger + in-memory status (dashboard) cez composite sink.
        services.AddSingleton<LoggerMcpAuditSink>();
        services.AddSingleton<InMemoryMcpStatus>();
        services.AddSingleton<IMcpStatus>(sp => sp.GetRequiredService<InMemoryMcpStatus>());
        services.AddSingleton<IMcpAuditSink>(sp => new CompositeMcpAuditSink(
        [
            sp.GetRequiredService<LoggerMcpAuditSink>(),
            sp.GetRequiredService<InMemoryMcpStatus>(),
        ]));

        // Pravidlá: F2 known-bad + F5 honeypot/canary.
        services.AddSingleton<IMcpRule, SuspiciousPathRule>();
        services.AddSingleton<IMcpRule, ServerErrorRule>();
        services.AddSingleton<IMcpRule, AuthProbeRule>();
        services.AddSingleton<IMcpRule, HoneypotRule>();
        services.AddSingleton<IMcpRule, CanaryRule>();
        services.AddSingleton<McpRuleEngine>();

        // F3 baseline + F4 behaviorálny detektor.
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IMcpBaselineStore, InMemoryMcpBaselineStore>();
        services.AddSingleton<IMcpBehavioralDetector, StatisticalBehavioralDetector>();

        // Control plane runtime stav (beh-time override režimu + lockdown).
        services.AddSingleton<IMcpControlState, InMemoryMcpControlState>();

        services.AddSingleton<IMcpGovernor, PassiveMcpGovernor>();

        // F5 integrity self-check (opt-in).
        if (options.IntegrityEnabled)
        {
            services.AddHostedService<McpIntegrityMonitor>();
        }

        return services;

        static string[] ReadArray(IConfigurationSection section, string key) =>
            section.GetSection(key).GetChildren()
                .Select(child => child.Value)
                .Where(value => !string.IsNullOrEmpty(value))
                .Select(value => value!)
                .ToArray();
    }
}
