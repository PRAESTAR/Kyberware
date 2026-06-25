namespace Kyberware.Core.Mcp;

/// <summary>
/// Štatistická baseline per-subjekt (fáza F3) — sleduje **akumulované riziko** v rolling okne.
/// Subjekt je pseudonymný (hash klientského identifikátora, bez PII) s krátkou TTL (= okno).
/// </summary>
public interface IMcpBaselineStore
{
    /// <summary>Pripočíta rizikový príspevok k baseline subjektu.</summary>
    void Observe(string subjectKey, int riskScore);

    /// <summary>Akumulované riziko subjektu v aktuálnom okne (0 ak neznámy/prázdny).</summary>
    int GetAccumulatedRisk(string subjectKey);
}
