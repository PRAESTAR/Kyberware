namespace Kyberware.Core.Mcp;

/// <summary>
/// Pozorovaný signál z niektorého <see cref="McpSeam"/>. **Bez PII** (GDPR, ADR-0011) — žiadne telá,
/// žiadne query stringy, žiadna IP v plaintexte; len metóda/cesta, výsledok a korelácia.
/// </summary>
/// <param name="OccurredAtUtc">Čas vzniku (UTC).</param>
/// <param name="Seam">Stykový bod pôvodu.</param>
/// <param name="Action">Akcia bez PII (napr. <c>GET /api/admin/health</c>).</param>
/// <param name="Outcome">Výsledok (napr. HTTP status).</param>
/// <param name="RiskScore">Rizikové skóre (F1 vždy 0 — skórovanie príde vo fáze F3).</param>
/// <param name="CorrelationId">Korelácia naprieč seamami (z <see cref="McpExecutionContext"/>).</param>
public sealed record McpSignal(
    DateTimeOffset OccurredAtUtc,
    McpSeam Seam,
    string Action,
    string Outcome,
    int RiskScore,
    string? CorrelationId);
