namespace Kyberware.Core.Mcp;

/// <summary>
/// Ambientný kontext volania pre MCP (<see cref="AsyncLocal{T}"/>) — nesie koreláciu celým
/// reťazcom seamov (edge → application → dáta), aby jadro malo úplný obraz jedného volania.
/// </summary>
public static class McpExecutionContext
{
    private static readonly AsyncLocal<string?> CorrelationIdLocal = new();

    /// <summary>Korelačný identifikátor aktuálneho volania (alebo <c>null</c> mimo požiadavky).</summary>
    public static string? CorrelationId
    {
        get => CorrelationIdLocal.Value;
        set => CorrelationIdLocal.Value = value;
    }
}
