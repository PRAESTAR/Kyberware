using System.Buffers;

namespace Kyberware.Core.Mcp.Rules;

/// <summary>
/// Known-bad signatúry v akcii/ceste — path traversal, scanner probes, pokus o prístup
/// k tajomstvám/admin nástrojom, náznaky SQLi/XSS. Stateless, bez PII.
/// </summary>
/// <remarks>
/// Beží na **každom** requeste, pričom drvivá väčšina nemá zásah. Preto najprv jeden vektorizovaný
/// prechod cez <see cref="SearchValues{T}"/> (SIMD, ordinal-ignore-case) namiesto N samostatných
/// <c>Contains</c> skenov; až pri zásahu (zriedkavé) sa dohľadá **ktorá** signatúra to bola —
/// v pôvodnom poradí, aby bol dôvod nálezu bit-za-bit rovnaký ako predtým.
/// </remarks>
public sealed class SuspiciousPathRule : IMcpRule
{
    private static readonly string[] BadSignatures =
    [
        "../", "..%2f", "..\\", "%2e%2e", "/.env", "/.git", "/.aws", "/wp-admin", "/wp-login",
        "/phpmyadmin", "/etc/passwd", "<script", "union select", "' or '1'='1", "; drop table",
    ];

    private static readonly SearchValues<string> Signatures =
        SearchValues.Create(BadSignatures, StringComparison.OrdinalIgnoreCase);

    public McpRuleVerdict Evaluate(McpSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        if (signal.Action.AsSpan().IndexOfAny(Signatures) < 0)
        {
            return McpRuleVerdict.None;
        }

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
