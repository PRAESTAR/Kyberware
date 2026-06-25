namespace Kyberware.Core.Mcp;

/// <summary>
/// Pozorovaný signál z niektorého <see cref="McpSeam"/>. **Bez PII** (GDPR, ADR-0011) — žiadne telá,
/// žiadne query stringy, žiadna IP v plaintexte; len metóda/cesta, výsledok a korelácia.
/// </summary>
/// <param name="OccurredAtUtc">Čas vzniku (UTC).</param>
/// <param name="Seam">Stykový bod pôvodu.</param>
/// <param name="Action">Akcia bez PII (napr. <c>GET /api/admin/health</c>).</param>
/// <param name="Outcome">Výsledok (napr. HTTP status).</param>
/// <param name="RiskScore">Rizikové skóre (F2 — vyhodnotené rule engine; 0 = bez nálezu).</param>
/// <param name="CorrelationId">Korelácia naprieč seamami (z <see cref="McpExecutionContext"/>).</param>
/// <param name="SubjectKey">Pseudonymný kľúč subjektu (hash, bez PII) pre baseline — <b>nelogovať</b>.</param>
/// <param name="Reason">Dôvod nálezu z pravidiel (bez PII), alebo <c>null</c>.</param>
public sealed record McpSignal(
    DateTimeOffset OccurredAtUtc,
    McpSeam Seam,
    string Action,
    string Outcome,
    int RiskScore,
    string? CorrelationId,
    string? SubjectKey = null,
    string? Reason = null);
