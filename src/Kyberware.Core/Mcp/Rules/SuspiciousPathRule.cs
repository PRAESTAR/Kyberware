namespace Kyberware.Core.Mcp.Rules;

/// <summary>
/// Known-bad signatúry v akcii/ceste — path traversal, scanner probes, pokus o prístup
/// k tajomstvám/admin nástrojom, náznaky SQLi/XSS. Stateless, bez PII.
/// </summary>
public sealed class SuspiciousPathRule : IMcpRule
{
    private static readonly string[] BadSignatures =
    [
        "../", "..%2f", "..\\", "%2e%2e", "/.env", "/.git", "/.aws", "/wp-admin", "/wp-login",
        "/phpmyadmin", "/etc/passwd", "<script", "union select", "' or '1'='1", "; drop table",
    ];

    public McpRuleVerdict Evaluate(McpSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        foreach (var signature in BadSignatures)
        {
            if (signal.Action.Contains(signature, StringComparison.OrdinalIgnoreCase))
            {
                return new McpRuleVerdict(80, $"Podozrivá signatúra: '{signature}'");
            }
        }

        return McpRuleVerdict.None;
    }
}
